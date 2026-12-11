using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Starlight.Admeme.MedTak.Components;

/// <summary>
/// A console for controlling subspace drops.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SubspaceDropConsoleComponent : Component
{
    [DataField]
    public float MaxRange = 5f;
}
