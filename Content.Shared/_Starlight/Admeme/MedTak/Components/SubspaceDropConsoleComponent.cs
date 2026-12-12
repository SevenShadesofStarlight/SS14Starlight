namespace Content.Shared._Starlight.Admeme.MedTak.Components;

/// <summary>
/// A console for controlling subspace drops.
/// </summary>
[RegisterComponent]
public sealed partial class SubspaceDropConsoleComponent : Component
{
    [DataField]
    public float MaxRange = 5f;
}
