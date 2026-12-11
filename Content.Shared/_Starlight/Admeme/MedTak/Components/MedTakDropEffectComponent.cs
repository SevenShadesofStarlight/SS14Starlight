using Robust.Shared.GameStates;

namespace Content.Shared._Starlight.Admeme.MedTak.Components;

/// <summary>
/// Marker for the drop shader.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class MedTakDropEffectComponent : Component
{
    [AutoNetworkedField]
    public TimeSpan StartTime;

    public TimeSpan? ClientStartTime;

    [AutoNetworkedField]
    public TimeSpan Duration = TimeSpan.FromSeconds(0.25);

    [AutoNetworkedField]
    public float MaxStrength = 20;
}
