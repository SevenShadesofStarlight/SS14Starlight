using Content.Shared._Starlight.Admeme.MedTak;

namespace Content.Server._Starlight.Admeme.MedTak;

[ByRefEvent]
public record struct SubspaceDropRequestedEvent(EntityUid Target, bool Result = false);

[ByRefEvent]
public record struct SubspaceDropCancelledEvent();

[ByRefEvent]
public record struct PlatformStatusQueryEvent(DropPlatformStatus Status = DropPlatformStatus.Ready);
