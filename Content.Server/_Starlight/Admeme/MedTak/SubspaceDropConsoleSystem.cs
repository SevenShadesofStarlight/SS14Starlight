using Content.Shared._Starlight.Admeme.MedTak.Components;
using Content.Shared._Starlight.Admeme.MedTak;
using System.Linq;
using Robust.Server.GameObjects;
using Robust.Shared.Timing;
using Content.Shared.Mind;
using Content.Shared.Roles.Jobs;
using Content.Shared.Implants.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Damage.Systems;
using Content.Shared.Damage.Components;

namespace Content.Server._Starlight.Admeme.MedTak;

public sealed partial class SubspaceDropConsoleSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private UserInterfaceSystem _uiSystem = default!;
    [Dependency] private MedTakClientImplantSystem _implantSystem = default!;
    [Dependency] private IGameTiming _time = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private SharedJobSystem _job = default!;
    [Dependency] private MobThresholdSystem _mobThresholdSystem = default!;
    [Dependency] private DamageableSystem _damageable = default!;

    private TimeSpan _nextCheck;
    private const int RefreshInterval = 1;
    private const float HighStatusThreshold = 0.33f;
    private const float LowStatusThreshold = 0.66f;

    public override void Update(float frameTime)
    {
        if (_time.CurTime < _nextCheck)
            return;
        _nextCheck = _time.CurTime + TimeSpan.FromSeconds(RefreshInterval);

        var consoles = AllEntityQuery<SubspaceDropConsoleComponent>();
        var beaconList = BuildBeaconList();
        var inactiveBeaconList = BuildClientList();
        while (consoles.MoveNext(out var uid, out var comp))
        {
            if (_uiSystem.IsUiOpen(uid, SubspaceDropConsoleUiKey.Key))
            {
                _uiSystem.SetUiState(uid, SubspaceDropConsoleUiKey.Key, BuildConsoleState(new Entity<SubspaceDropConsoleComponent>(uid, comp), beaconList, inactiveBeaconList));
            }
        }
    }

    [SubscribeLocalEvent]
    private void OnDropConfirmed(Entity<SubspaceDropConsoleComponent> ent, ref SubspaceDropConfirmMessage msg)
    {
        if (!TryGetEntity(msg.Target, out var client) || !HasComp<MedTakActiveBeaconComponent>(client))
            return;

        var platform = GetDropPlatform(ent);

        if (platform is null)
            return;

        var dropEvent = new SubspaceDropRequestedEvent(client.Value);
        RaiseLocalEvent(platform.Value, ref dropEvent);

        if (!dropEvent.Result)
            return;

        PushConsoleState(ent);
    }

    [SubscribeLocalEvent]
    private void OnDropCancelled(Entity<SubspaceDropConsoleComponent> ent, ref SubspaceDropCancelMessage msg)
    {
        var platform = GetDropPlatform(ent);

        if (platform is null)
            return;

        var cancelEvent = new SubspaceDropCanceledEvent();
        RaiseLocalEvent(platform.Value, ref cancelEvent);

        PushConsoleState(ent);
    }

    private EntityUid? GetDropPlatform(Entity<SubspaceDropConsoleComponent> ent)
    {
        var platforms = AllEntityQuery<SubspaceDropPlatformComponent>();
        List<EntityUid> selectedPlatforms = new();
        var consolePosition = _transform.GetMapCoordinates(ent);

        while (platforms.MoveNext(out var uid, out _))
            if (_transform.GetMapCoordinates(uid).MapId == consolePosition.MapId
            && ((consolePosition.Position - _transform.GetMapCoordinates(uid).Position).LengthSquared() <= (ent.Comp.MaxRange * ent.Comp.MaxRange)))
                selectedPlatforms.Add(uid);

        return selectedPlatforms.Any() ? selectedPlatforms.MinBy(platform => (consolePosition.Position - _transform.GetMapCoordinates(platform).Position).LengthSquared()) : null;
    }

    [SubscribeLocalEvent]
    private void OnUiOpened(Entity<SubspaceDropConsoleComponent> ent, ref BoundUIOpenedEvent args) => PushConsoleState(ent);

    private void PushConsoleState(Entity<SubspaceDropConsoleComponent> ent)
    {
        var beaconList = BuildBeaconList();
        var inactiveBeaconList = BuildClientList();
        _uiSystem.SetUiState(ent.Owner, SubspaceDropConsoleUiKey.Key, BuildConsoleState(ent, beaconList, inactiveBeaconList));
    }

    private SubspaceDropConsoleState BuildConsoleState(Entity<SubspaceDropConsoleComponent> ent, List<MedTakClientEntry> beaconList, List<MedTakInactiveClientEntry> inactiveBeaconList)
    {
        var state = new SubspaceDropConsoleState() { ActiveBeacons = beaconList, InactiveBeacons = inactiveBeaconList };

        var platform = GetDropPlatform(ent);
        if (platform is not null && TryComp<SubspaceDropPlatformComponent>(platform, out var platformComp))
        {
            state.ChargeDuration = platformComp.ChargeDuration;
            state.ChargeEndTime = platformComp.DoAfterEnds;

            var query = new PlatformStatusQueryEvent();
            RaiseLocalEvent(platform.Value, ref query);
            state.PlatformStatus = query.Status;
        }
        else
            state.PlatformStatus = DropPlatformStatus.NoPlatform;

        return state;
    }

    private List<MedTakClientEntry> BuildBeaconList()
    {
        var beacons = AllEntityQuery<MedTakActiveBeaconComponent>();
        List<MedTakClientEntry> active = new();

        while (beacons.MoveNext(out var uid, out var comp))
        {
            if (!TryComp<MedTakClientBeaconComponent>(comp.TriggeringImplant, out var beaconComp))
                continue;

            var jobName = "job-name-unknown";
            var jobIcon = MedTakClientEntry.NoIdProto;

            if (_mind.TryGetMind(uid, out var mindId, out _) && _job.MindTryGetJob(mindId, out var jobProto) && jobProto is not null)
            {
                jobName = jobProto.Name;
                jobIcon = jobProto.Icon;
            }

            // Calculate when the beacon will expire
            var endTime = TimeSpan.FromSeconds(_implantSystem.GetCurrentCharge(new Entity<MedTakClientBeaconComponent>(comp.TriggeringImplant.Value, beaconComp))) + _time.CurTime;

            active.Add(new MedTakClientEntry
            {
                Id = GetNetEntity(uid),
                Name = MetaData(uid).EntityName,
                EndTime = endTime,
                Tier = beaconComp.ImplantTier,
                Colour = beaconComp.AlertColour,
                Job = Loc.GetString(jobName),
                JobIcon = jobIcon,
                Location = comp.TriggerLocation ?? Loc.GetString("drop-console-client-location-unknown-label")
            });
        }

        return active.OrderBy(entry => entry.EndTime).ThenBy(entry => entry.Name).ToList();
    }

    private List<MedTakInactiveClientEntry> BuildClientList()
    {
        List<MedTakInactiveClientEntry> clients = new();

        var inactive = AllEntityQuery<MedTakClientBeaconComponent, SubdermalImplantComponent>();
        while (inactive.MoveNext(out var uid, out var beaconComp, out var implantComp))
        {
            if (implantComp.ImplantedEntity is not { } client)
                continue;

            if (HasComp<MedTakActiveBeaconComponent>(client))
                continue;

            clients.Add(new MedTakInactiveClientEntry
            {
                Colour = beaconComp.AlertColour,
                HealthStatus = GetHealthStatus(client),
                Name = MetaData(client).EntityName,
                Tier = beaconComp.ImplantTier
            });
        }

        return clients.OrderBy(client => client.Name).ToList();
    }

    private ClientHealthStatus GetHealthStatus(EntityUid client)
    {
        if (!TryComp<MobStateComponent>(client, out var clientState) || !HasComp<DamageableComponent>(client))
            return ClientHealthStatus.Unknown;

        var state = clientState.CurrentState switch
        {
            MobState.Dead => ClientHealthStatus.Stat0,
            MobState.Critical or MobState.SoftCritical => ClientHealthStatus.Stat1,
            MobState.Alive => GetLivingStatus(client),
            _ => ClientHealthStatus.Unknown
        };
        return state;
    }

    private ClientHealthStatus GetLivingStatus(EntityUid client)
    {
        if (!_mobThresholdSystem.TryGetThresholdForState(client, MobState.SoftCritical, out var incapThreshold))
            incapThreshold = _mobThresholdSystem.GetThresholdForState(client, MobState.Critical);

        if (incapThreshold == 0)
            return ClientHealthStatus.Unknown;

        return (float)(_damageable.GetTotalDamage(client).Float() / incapThreshold) switch
        {
            < HighStatusThreshold => ClientHealthStatus.Stat4,
            < LowStatusThreshold => ClientHealthStatus.Stat3,
            _ => ClientHealthStatus.Stat2
        };
    }
}
