using System.Linq;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Inventory;
using Robust.Shared.Map;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared._Starlight.Admeme.MedTak.Components;
using Robust.Shared.Physics.Systems;
using System.Numerics;
using Content.Shared.Physics;
using Robust.Shared.Physics.Dynamics;
using Robust.Shared.Map.Components;
using Content.Shared._Starlight.Admeme.MedTak;
using Content.Shared.DoAfter;
using Content.Server.Power.Components;
using Robust.Shared.Timing;
using Robust.Shared.Audio.Systems;

namespace Content.Server._Starlight.Admeme.MedTak;

public sealed partial class SubspaceDropSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private PullingSystem _pullingSystem = default!;
    [Dependency] private SharedBuckleSystem _buckle = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private IGameTiming _time = default!;

    private const float StepSize = 0.5f;
    private const int StepCount = 6;
    private const float MinSpacing = 0.7f;

    private const float RefreshInterval = 0.25f;
    private TimeSpan _nextCheck;

    public override void Update(float frameTime)
    {
        if (_time.CurTime < _nextCheck)
            return;
        _nextCheck = _time.CurTime + TimeSpan.FromSeconds(RefreshInterval);

        var activeBeacons = EntityQueryEnumerator<MedTakActiveBeaconComponent>().MoveNext(out _);

        var platforms = EntityQueryEnumerator<SubspaceDropPlatformComponent>();
        while (platforms.MoveNext(out var uid, out var comp))
        {
            var powered = IsPowered(uid);

            if (!powered)
                comp.LastOccupied = null;
            else if(GetTravelers(uid).Any())
                comp.LastOccupied = _time.CurTime;

            _appearance.SetData(uid, DropPlatformVisuals.GridActive, comp.LastOccupied is not null && _time.CurTime - comp.LastOccupied < comp.LingerDuration);
            _appearance.SetData(uid, DropPlatformVisuals.Powered, powered);
            _appearance.SetData(uid, DropPlatformVisuals.BeaconActive, powered && activeBeacons);
            _appearance.SetData(uid, DropPlatformVisuals.Charging, powered && comp.DoAfterEnds is not null);
        }
    }

    [SubscribeLocalEvent]
    private void OnDropRequested(Entity<SubspaceDropPlatformComponent> ent, ref SubspaceDropRequestedEvent args)
    {
        var doAfterArgs = new DoAfterArgs(EntityManager, ent, ent.Comp.ChargeDuration, new SubspaceChargeDoAfterEvent(), eventTarget: ent, target: args.Target)
        {
            AttemptFrequency = AttemptFrequency.EveryTick,
            DistanceThreshold = null,
            RequireCanInteract = false,
            CancelDuplicate = false,
            Hidden = true
        };

        args.Result = _doAfter.TryStartDoAfter(doAfterArgs, out var id);

        if (args.Result)
        {
            _audio.PlayPvs(ent.Comp.ChargeSound, ent);
            ent.Comp.CurrentDoAfterId = id;
            ent.Comp.DoAfterEnds = _time.CurTime + ent.Comp.ChargeDuration;
        }
    }

    [SubscribeLocalEvent]
    private void OnDropCancelled(Entity<SubspaceDropPlatformComponent> ent, ref SubspaceDropCanceledEvent args)
    {
        if (ent.Comp.CurrentDoAfterId is null)
            return;

        _doAfter.Cancel(ent.Comp.CurrentDoAfterId);
        ent.Comp.CurrentDoAfterId = null;
        ent.Comp.DoAfterEnds = null;
    }

    [SubscribeLocalEvent]
    private void OnDoAfterAttempt(EntityUid uid, SubspaceDropPlatformComponent comp, DoAfterAttemptEvent<SubspaceChargeDoAfterEvent> args)
    {
        if (!HasComp<MedTakActiveBeaconComponent>(args.DoAfter.Args.Target)
        || !IsPowered(uid)
        || !GetTravelers(uid).Any())
        {
            _appearance.SetData(uid, DropPlatformVisuals.Charging, false);
            args.Cancel();
        }
    }

    [SubscribeLocalEvent]
    private void OnDoAfterCompleted(Entity<SubspaceDropPlatformComponent> ent, ref SubspaceChargeDoAfterEvent args)
    {
        ent.Comp.CurrentDoAfterId = null;
        ent.Comp.DoAfterEnds = null;

        if (args.Cancelled)
            return;
        args.Handled = true;

        if (args.Target is null)
            return;

        _appearance.SetData(ent, DropPlatformVisuals.Charging, false);
        PerformSubspaceDrop(ent, args.Target.Value);
    }

    [SubscribeLocalEvent]
    private void OnStatusQuery(Entity<SubspaceDropPlatformComponent> ent, ref PlatformStatusQueryEvent args)
    {
        if (!IsPowered(ent))
            args.Status = DropPlatformStatus.NoPower;
        else if (!GetTravelers(ent).Any())
            args.Status = DropPlatformStatus.NoAnchors;
    }

    private void PerformSubspaceDrop(Entity<SubspaceDropPlatformComponent> ent, EntityUid target)
    {
        var originPoint = _transform.GetMapCoordinates(ent);
        var destinationPoint = _transform.GetMapCoordinates(target);
        Entity<MapGridComponent>? destinationGridEnt = null;

        // Calculate the difference in grid rotations to make sure the arrival point is relative to grid orientation
        Angle destinationRotation = Angle.Zero;
        if (_map.TryFindGridAt(destinationPoint, out var destinationGridId, out var destinationGridComp))
        {
            destinationRotation = _transform.GetWorldRotation(destinationGridId);
            destinationGridEnt = new Entity<MapGridComponent>(destinationGridId, destinationGridComp);
        }
        var rotationDifference = destinationRotation - _transform.GetWorldRotation(ent);

        var travelers = GetTravelers(ent);

        var takenPositions = new List<Vector2>();
        var offsets = GenerateOffsets();

        foreach (var traveler in travelers)
        {
            var correctedOffset = rotationDifference.RotateVec(_transform.GetMapCoordinates(traveler).Position - originPoint.Position);
            var idealPosition = new MapCoordinates(correctedOffset + destinationPoint.Position, destinationPoint.MapId);

            var landingPosition = FindLandingSpot(idealPosition, offsets, destinationRotation, takenPositions, destinationPoint, destinationGridEnt);

            ClearPullsAndBuckles(traveler);

            _transform.SetMapCoordinates(traveler, landingPosition);

            var shader = EnsureComp<MedTakDropEffectComponent>(traveler);
            shader.StartTime = _time.CurTime;
            Dirty(new Entity<MedTakDropEffectComponent>(traveler, shader));

            _audio.PlayPvs(ent.Comp.ArrivalSound, traveler);

            takenPositions.Add(landingPosition.Position);
        }

        if (travelers.Count > 0)
        {
            if (!TryComp<MedTakActiveBeaconComponent>(target, out var beaconComp))
                return;

            if (beaconComp.TriggeringImplant is null)
                return;

            var dropEvent = new SubspaceDropCompletedEvent(ent.Owner);
            RaiseLocalEvent(beaconComp.TriggeringImplant.Value, ref dropEvent);
        }
    }

    private HashSet<EntityUid> GetTravelers(EntityUid uid) => _lookup.GetEntitiesIntersecting(uid).Where(HasSubspaceAnchor).ToHashSet();

    /// <summary>
    /// Checks if a traveler can occupy the specified location
    /// </summary>
    /// <param name="targetPosition">The centre of the area that should be checked</param>
    private bool CanOccupySpace(MapCoordinates targetPosition)
    {
        var box = Box2.CenteredAround(targetPosition.Position, new Vector2(MinSpacing, MinSpacing));

        var filterArgs = new FixtureQueryArgs(new QueryFilter
        {
            LayerBits = (long)CollisionGroup.MobLayer,
            MaskBits = (long)CollisionGroup.MobMask,
            Flags = QueryFlags.Dynamic | QueryFlags.Static,
        });

        var intersectingFixtures = new HashSet<FixtureProxy>();

        _lookup.GetFixturesIntersecting(targetPosition.MapId, box, intersectingFixtures, filterArgs);

        return intersectingFixtures.Count == 0;
    }

    /// <summary>
    /// Generates a list of positions, in intervals of <see cref="StepSize"/>
    /// </summary>
    /// <returns>A grid of positions, sorted by their proximity to 0, 0</returns>
    private List<Vector2> GenerateOffsets()
    {
        var offsets = new List<Vector2>();

        for (var x = -StepCount; x <= StepCount; x++)
        {
            for (var y = -StepCount; y <= StepCount; y++)
            {
                offsets.Add(new Vector2(x * StepSize, y * StepSize));
            }
        }

        offsets = offsets.OrderBy(offset => offset.LengthSquared()).ToList();

        return offsets;
    }

    private MapCoordinates FindLandingSpot(MapCoordinates idealPosition, List<Vector2> offsets, Angle destinationRotation, List<Vector2> takenPositions, MapCoordinates clientPosition, Entity<MapGridComponent>? gridEnt)
    {
        var firstPosition = SearchForLandingSpot(idealPosition, offsets, destinationRotation, takenPositions, clientPosition, gridEnt);
        if (firstPosition is not null)
            return firstPosition.Value;

        var emptyPositions = new List<Vector2>();
        var secondPosition = SearchForLandingSpot(idealPosition, offsets, destinationRotation, emptyPositions, clientPosition, gridEnt);

        return secondPosition ?? idealPosition;
    }

    private MapCoordinates? SearchForLandingSpot(MapCoordinates idealPosition, List<Vector2> offsets, Angle destinationRotation, List<Vector2> takenPositions, MapCoordinates clientPosition, Entity<MapGridComponent>? gridEnt)
    {
        foreach (var offset in offsets)
        {
            var targetPosition = new MapCoordinates(destinationRotation.RotateVec(offset) + idealPosition.Position, idealPosition.MapId);
            if (IsValidLocation(targetPosition, clientPosition, takenPositions))
                return targetPosition;

            if (gridEnt is not null)
            {
                var ent = gridEnt.Value;
                var gridTile = _map.CoordinatesToTile(ent, ent, targetPosition);
                var snappedPosition = new MapCoordinates(_map.GridTileToWorldPos(ent, ent, gridTile), targetPosition.MapId);

                if (IsValidLocation(snappedPosition, clientPosition, takenPositions))
                    return snappedPosition;
            }
        }
        return null;
    }

    /// <summary>
    /// Checks if the location is a valid place to land a traveler:
    /// First checks if it is too close to the client,
    /// Then checks if it is too close to any positions marked as taken by other operators,
    /// Then checks if the space can physically be occupied.
    /// </summary>
    /// <param name="targetPosition">The position it is attempting to place a traveler in</param>
    /// <param name="clientPosition">The position of the client, or reference point for the drop</param>
    /// <param name="takenPositions">Positions already marked as occpued by other travelers</param>
    private bool IsValidLocation(MapCoordinates targetPosition, MapCoordinates clientPosition, List<Vector2> takenPositions) =>
        ((targetPosition.Position - clientPosition.Position).LengthSquared() > (MinSpacing * MinSpacing)) &&
        !takenPositions.Any(takenPosition => (targetPosition.Position - takenPosition).LengthSquared() < (MinSpacing * MinSpacing))
        && CanOccupySpace(targetPosition);

    /// <summary>
    /// Cancels any pull joints going to or coming from the specified entity, and cancels any buckles affecting them
    /// </summary>
    /// <param name="uid">The target being cleared of pull joints and buckles</param>
    private void ClearPullsAndBuckles(EntityUid uid)
    {
        // Cancel any pull joints
        if (TryComp<PullableComponent>(uid, out var pull) && _pullingSystem.IsPulled(uid, pull))
            _pullingSystem.TryStopPull(uid, pull);

        if (TryComp<PullerComponent>(uid, out var puller) && TryComp<PullableComponent>(puller.Pulling, out var pullable))
            _pullingSystem.TryStopPull(puller.Pulling.Value, pullable);

        // Unbuckle
        if (HasComp<BuckleComponent>(uid) && _buckle.IsBuckled(uid))
            _buckle.TryUnbuckle(uid, uid, false);
    }

    /// <summary>
    /// Checks if an entity either has the <see cref="SubspaceAnchorComponent"/>
    /// or is wearing an item in their outerclothing slot that has the component.
    /// </summary>
    /// <param name="uid">The entity being checked</param>
    private bool HasSubspaceAnchor(EntityUid uid)
    {
        // Check if either the entity itself or its hardsuit has the right component
        if (HasComp<SubspaceAnchorComponent>(uid))
            return true;

        if (_inventory.TryGetSlotEntity(uid, "outerClothing", out var outer) && HasComp<SubspaceAnchorComponent>(outer))
            return true;

        return false;
    }

    private bool IsPowered(EntityUid uid) => TryComp<PowerConsumerComponent>(uid, out var powerComp) && MathHelper.CloseToPercent(powerComp.ReceivedPower, powerComp.DrawRate);
}
