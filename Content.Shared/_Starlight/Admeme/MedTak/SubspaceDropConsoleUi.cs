using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Starlight.Admeme.MedTak;

[Serializable, NetSerializable]
public enum SubspaceDropConsoleUiKey
{
    Key
}

[Serializable, NetSerializable]
public sealed class SubspaceDropConsoleState : BoundUserInterfaceState
{
    public List<MedTakClientEntry> ActiveBeacons = new();
    public List<MedTakInactiveClientEntry> InactiveBeacons = new();
    public TimeSpan? ChargeEndTime;
    public TimeSpan? ChargeDuration;
    public DropPlatformStatus PlatformStatus;
}

[Serializable, NetSerializable]
public sealed class SubspaceDropConfirmMessage : BoundUserInterfaceMessage
{
    public NetEntity Target;
}

[Serializable, NetSerializable]
public sealed class SubspaceDropCancelMessage : BoundUserInterfaceMessage { }

[Serializable, NetSerializable]
public sealed class MedTakClientEntry
{
    public const string UnknownIdProto = "JobIconUnknown";
    public const string NoIdProto = "JobIconNoId";
    public NetEntity Id;
    public required string Name;
    public TimeSpan EndTime;
    public required string Tier;
    public Color Colour;
    public required string Job;
    public required string JobIcon;
    public required string Location;
}

[Serializable, NetSerializable]
public sealed class MedTakInactiveClientEntry
{
    public required string Name;
    public required string Tier;
    public Color Colour;
    public ClientHealthStatus HealthStatus;
}

[Serializable, NetSerializable]
public enum DropPlatformStatus { Ready, NoPlatform, NoPower, NoAnchors }

[Serializable, NetSerializable]
public enum ClientHealthStatus { Unknown, Stat0, Stat1, Stat2, Stat3, Stat4 }
