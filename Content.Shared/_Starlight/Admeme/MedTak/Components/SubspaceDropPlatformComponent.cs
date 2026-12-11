using Content.Shared.DoAfter;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._Starlight.Admeme.MedTak.Components;

/// <summary>
/// Used to tag a Subspace drop platform.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SubspaceDropPlatformComponent : Component
{
    public const string AnimationKey = "flick_animation";

    /// <summary>
    /// How long it takes to charge the platform.
    /// </summary>
    [DataField]
    public TimeSpan ChargeDuration = TimeSpan.FromSeconds(5);

    public DoAfterId? CurrentDoAfterId;
    public TimeSpan? DoAfterEnds;

    /// <summary>
    /// How long the platform surface stays lit after no anchors are present on it.
    /// </summary>
    [DataField]
    public TimeSpan LingerDuration = TimeSpan.FromSeconds(2);
    public TimeSpan? LastOccupied;

    public float StepSize = 0.5f;
    public int StepCount = 6;
    public float MinSpacing = 0.7f;

    public bool? GridActive;

    /// <summary>
    /// The sound to play when starting the charge doafter. (placeholder)
    /// </summary>
    [DataField]
    public SoundSpecifier? ChargeSound = new SoundPathSpecifier("/Audio/Effects/Shuttle/hyperspace_begin.ogg");

    /// <summary>
    /// The sound to play when a traveler arrives at their destination. (placeholder)
    /// </summary>
    [DataField]
    public SoundSpecifier? ArrivalSound = new SoundPathSpecifier("/Audio/Effects/Lightning/lightningbolt.ogg");
}
