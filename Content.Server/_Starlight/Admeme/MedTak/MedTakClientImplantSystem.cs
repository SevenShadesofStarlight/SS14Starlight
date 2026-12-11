using Content.Shared._Starlight.Admeme.MedTak.Components;
using Content.Shared.Implants;
using Content.Shared.Mobs;
using Robust.Shared.Timing;
using Content.Shared.Implants.Components;
using Content.Shared._Starlight.Admeme.MedTak;
using Content.Server.Pinpointer;
using Robust.Shared.Utility;
using Content.Server.Radio.EntitySystems;
using Robust.Shared.Prototypes;
using Robust.Shared.Map;
using Content.Shared.Coordinates;
using Robust.Shared.Containers;

namespace Content.Server._Starlight.Admeme.MedTak;

public sealed partial class MedTakClientImplantSystem : EntitySystem
{
    [Dependency] private NavMapSystem _navMap = default!;
    [Dependency] private IGameTiming _time = default!;
    [Dependency] private RadioSystem _radio = default!;
    [Dependency] private IPrototypeManager _prototypeManager = default!;
    [Dependency] private SharedContainerSystem _container = null!;
    [Dependency] private SharedTransformSystem _transform = default!;

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<MedTakClientBeaconComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.LastCharge = ent.Comp.MaxCharge;
        ent.Comp.LastUpdate = _time.CurTime;
        ent.Comp.Draining = false;
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnImplantRemoved(Entity<MedTakClientBeaconComponent> ent, ref ImplantRemovedEvent args) => DisableBeacon(ent, args.Implanted);

    public override void Update(float frameTime)
    {
        var beacons = EntityQueryEnumerator<MedTakClientBeaconComponent>();

        while (beacons.MoveNext(out var uid, out var comp))
        {
            var ent = new Entity<MedTakClientBeaconComponent>(uid, comp);
            if (!TryComp<SubdermalImplantComponent>(uid, out var implantComp))
                continue;

            if (!comp.Draining || GetCurrentCharge(ent) > 0f)
                continue;

            var client = implantComp.ImplantedEntity;
            DisableBeacon(ent, client);

            if (client is null)
                continue;

            var message = Loc.GetString("client-tracker-shutdown",
            ("colour", comp.AlertColour.ToHex()),
            ("tier", comp.ImplantTier),
            ("client", FormattedMessage.RemoveMarkupOrThrow(MetaData(client.Value).EntityName)),
            ("location", FormattedMessage.RemoveMarkupOrThrow(_navMap.GetNearestBeaconString(client.Value))));

            _radio.SendRadioMessage(uid, message, _prototypeManager.Index(comp.RadioChannel), uid, escapeMarkup: false);
        }

        var activeBeacons = EntityQueryEnumerator<MedTakActiveBeaconComponent>();

        while (activeBeacons.MoveNext(out var uid, out var comp))
        {
            if (!TryComp<MedTakClientBeaconComponent>(comp.TriggeringImplant, out var beaconComp))
                continue;

            var target = _container.TryGetOuterContainer(uid, Transform(uid), out var container) ? container.Owner : uid;

            if (comp.HologramEntity is null || Deleted(comp.HologramEntity))
                comp.HologramEntity = SpawnAttachedTo(beaconComp.HologramProtoId, uid.ToCoordinates());

            if (Transform(comp.HologramEntity.Value).ParentUid == target)
                continue;

            _transform.SetCoordinates(comp.HologramEntity.Value, target.ToCoordinates());
        }
    }

    private void UpdateHologram(EntityUid? clientId, MedTakClientBeaconComponent comp)
    {

    }

    [SubscribeLocalEvent]
    private void OnMobStateRelay(EntityUid uid, MedTakClientBeaconComponent comp, ImplantRelayEvent<MobStateChangedEvent> args)
    {
        var ent = new Entity<MedTakClientBeaconComponent>(uid, comp);

        var newMobState = args.Args.NewMobState;
        var oldMobState = args.Args.OldMobState;

        var beaconLocation = FormattedMessage.RemoveMarkupOrThrow(_navMap.GetNearestBeaconString(args.ImplantedEntity));

        var result = (oldMobState, newMobState) switch
        {
            (MobState.Alive or MobState.SoftCritical, MobState.Critical or MobState.Dead) => BeaconAction.Add, // Alive/Soft Critical => Dead or Critical
            (MobState.Dead or MobState.Critical or MobState.SoftCritical, MobState.Alive) => BeaconAction.Remove, // Dead/Critical/Soft Critical => Alive
            _ => BeaconAction.None
        };

        switch (result)
        {
            case BeaconAction.Add:
                UpdateCharge(ent);
                if (GetCurrentCharge(ent) < comp.MaxCharge)
                    break;

                comp.Draining = true;
                Dirty(ent);
                var beaconComp = EnsureComp<MedTakActiveBeaconComponent>(args.ImplantedEntity);

                beaconComp.TriggeringImplant = uid;
                beaconComp.TriggerLocation = beaconLocation;

                beaconComp.HologramEntity ??= SpawnAttachedTo(comp.HologramProtoId, args.ImplantedEntity.ToCoordinates());

                break;
            case BeaconAction.Remove:
                DisableBeacon(ent, args.ImplantedEntity);
                break;
        }

        var alert = (oldMobState, newMobState) switch
        {
            (MobState.Alive or MobState.SoftCritical or MobState.Critical, MobState.Dead) => "client-tracker-alert-dead", // Dead
            (MobState.Dead, MobState.Alive or MobState.SoftCritical or MobState.Critical) => "client-tracker-alert-revive", // Revived
            (MobState.Alive, MobState.SoftCritical) => "client-tracker-alert-soft-crit", // Soft crit
            (MobState.Alive or MobState.SoftCritical, MobState.Critical) => "client-tracker-alert-crit", // Regular crit
            (MobState.SoftCritical or MobState.Critical, MobState.Alive) => "client-tracker-alert-stabilised", // Alive
            _ => null // Don't send a message
        };

        if (alert is null)
            return;

        string beaconStatus;
        if (!comp.Draining)
            beaconStatus = GetCurrentCharge(ent) < comp.MaxCharge ? "client-tracker-beacon-not-ready" : "client-tracker-beacon-ready";
        else
            beaconStatus = "client-tracker-beacon-active";

        var message = Loc.GetString("client-tracker-message",
        ("colour", comp.AlertColour.ToHex()),
        ("tier", comp.ImplantTier),
        ("client", FormattedMessage.RemoveMarkupOrThrow(MetaData(args.ImplantedEntity).EntityName)),
        ("alert", Loc.GetString(alert)),
        ("location", beaconLocation),
        ("beaconStatus", Loc.GetString(beaconStatus)));

        _radio.SendRadioMessage(uid, message, _prototypeManager.Index(comp.RadioChannel), uid, escapeMarkup: false);
    }

    [SubscribeLocalEvent]
    private void OnDropEvent(EntityUid uid, MedTakClientBeaconComponent comp, ref SubspaceDropCompletedEvent args)
    {
        if (TryComp<SubdermalImplantComponent>(uid, out var implantComp))
            DisableBeacon(new Entity<MedTakClientBeaconComponent>(uid, comp), implantComp.ImplantedEntity);
    }

    [SubscribeLocalEvent]
    private void OnBeaconDeactivated(Entity<MedTakActiveBeaconComponent> ent, ref ComponentShutdown args) => QueueDel(ent.Comp.HologramEntity);

    private void DisableBeacon(Entity<MedTakClientBeaconComponent> ent, EntityUid? implantedEntity)
    {
        UpdateCharge(ent);
        ent.Comp.Draining = false;
        Dirty(ent);
        if (implantedEntity is not null)
            RemComp<MedTakActiveBeaconComponent>(implantedEntity.Value);
    }

    private void UpdateCharge(Entity<MedTakClientBeaconComponent> ent)
    {
        ent.Comp.LastCharge = GetCurrentCharge(ent);
        ent.Comp.LastUpdate = _time.CurTime;
        Dirty(ent);
    }

    public float GetCurrentCharge(Entity<MedTakClientBeaconComponent> ent)
    {
        var timeElapsed = _time.CurTime - ent.Comp.LastUpdate;
        var currentCharge = ent.Comp.Draining ? ent.Comp.LastCharge - ((float)timeElapsed.TotalSeconds)
                                            : ent.Comp.LastCharge + (ent.Comp.RechargeRate * ((float)timeElapsed.TotalSeconds));

        return float.Clamp(currentCharge, 0f, ent.Comp.MaxCharge);
    }
}

public enum BeaconAction : byte
{
    None = 0,
    Add = 1,
    Remove = 2
}
