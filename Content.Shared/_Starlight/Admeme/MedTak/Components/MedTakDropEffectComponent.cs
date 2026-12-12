using Robust.Shared.GameStates;

namespace Content.Shared._Starlight.Admeme.MedTak.Components;

/// <summary>
/// Marker for the drop shader.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class MedTakDropEffectComponent : Component
{
    public TimeSpan StartTime;

    public TimeSpan? ClientStartTime;

    public TimeSpan Duration = TimeSpan.FromSeconds(0.25);

    public float MaxStrength = 20f;
}
