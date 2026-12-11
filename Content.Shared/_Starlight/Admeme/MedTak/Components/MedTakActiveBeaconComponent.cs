using Robust.Shared.GameStates;

namespace Content.Shared._Starlight.Admeme.MedTak.Components;

/// <summary>
/// Used to tag an entity whose beacon is currently active and can be targeted for a Subspace drop.
/// </summary>
[RegisterComponent]
public sealed partial class MedTakActiveBeaconComponent : Component
{
    [ViewVariables]
    public EntityUid? HologramEntity;
    public EntityUid? TriggeringImplant;
    public string? TriggerLocation;
}
