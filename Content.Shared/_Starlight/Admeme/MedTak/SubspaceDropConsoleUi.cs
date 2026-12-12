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
    public List<MedTakInactiveClientEntry> InactiveClients = new();

    // Game time, null when not charging.
    public TimeSpan? ChargeEndTime;
    public TimeSpan? ChargeDuration;
    public DropPlatformStatus PlatformStatus;
}

[Serializable, NetSerializable]
public sealed class SubspaceDropConfirmMessage : BoundUserInterfaceMessage
{
    public required NetEntity Target;
}

[Serializable, NetSerializable]
public sealed class SubspaceDropCancelMessage : BoundUserInterfaceMessage { }

[Serializable, NetSerializable]
public sealed class MedTakClientEntry
{
    public const string UnknownIdProto = "JobIconUnknown";
    public const string NoIdProto = "JobIconNoId";
    public required NetEntity Id;
    public required string Name;
    public required TimeSpan EndTime;
    public required string Tier;
    public required Color Colour;
    public required string Job;
    public required string JobIcon;
    public required string Location;
}

[Serializable, NetSerializable]
public sealed class MedTakInactiveClientEntry
{
    public required string Name;
    public required string Tier;
    public required Color Colour;
    public required ClientHealthStatus HealthStatus;
}

[Serializable, NetSerializable]
public enum DropPlatformStatus { Ready, NoPlatform, NoPower, NoAnchors }

/// <summary>
/// Stat 0 = Dead, Stat 1 = Critical, Stat 2 = Bad, Stat 3 = Okay, Stat 4 = Good. Unknown is... Unknown.
/// </summary>
[Serializable, NetSerializable]
public enum ClientHealthStatus { Unknown, Stat0, Stat1, Stat2, Stat3, Stat4 }
