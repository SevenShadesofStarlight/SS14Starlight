using Content.Shared.Radio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Starlight.Admeme.MedTak.Components;

/// <summary>
/// Determines the characteristics of a MedTak client beacon.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class MedTakClientBeaconComponent : Component
{
    /// <summary>
    /// The maximum time the implant can be active for before being disabled.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float MaxCharge = 60f;

    /// <summary>
    /// The amount of charge restored per second while the implant is not active.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float RechargeRate = 0.06f;

    /// <summary>
    /// Charge as of last update.
    /// </summary>
    [AutoNetworkedField, ViewVariables(VVAccess.ReadOnly)]
    public float LastCharge;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoNetworkedField, AutoPausedField]
    public TimeSpan LastUpdate;

    [AutoNetworkedField, ViewVariables(VVAccess.ReadOnly)]
    public bool Draining;

    [DataField]
    public string ImplantTier = "Gold Client";

    [DataField]
    public Color AlertColour = Color.FromHex("#FFD700");

    [DataField]
    public ProtoId<RadioChannelPrototype> RadioChannel = "MedTak";

    [DataField]
    public EntProtoId HologramProtoId = "MedTakHologram";
}
