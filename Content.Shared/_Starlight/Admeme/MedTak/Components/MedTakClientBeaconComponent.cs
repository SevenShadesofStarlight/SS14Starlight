using Content.Shared.Radio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Starlight.Admeme.MedTak.Components;

/// <summary>
/// Determines the characteristics of a MedTak client beacon.
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class MedTakClientBeaconComponent : Component
{
    /// <summary>
    /// The maximum time the implant can be active for before being disabled.
    /// </summary>
    [DataField]
    public float MaxCharge = 60f;

    /// <summary>
    /// The amount of charge restored per second while the implant is not active.
    /// </summary>
    [DataField]
    public float RechargeRate = 0.06f;

    public float LastCharge;

    [AutoPausedField]
    public TimeSpan LastUpdate;

    [ViewVariables(VVAccess.ReadOnly)]
    public bool Draining;

    /// <summary>
    /// The string for the tier of implant this is.
    /// </summary>
    [DataField]
    public string ImplantTier = "Gold Client";

    /// <summary>
    /// Colour of the implant's tier.
    /// </summary>
    [DataField]
    public Color AlertColour = Color.FromHex("#FFD700");

    [DataField]
    public ProtoId<RadioChannelPrototype> RadioChannel = "MedTak";

    [DataField]
    public EntProtoId HologramProtoId = "MedTakHologram";
}
