using Robust.Shared.Serialization;

namespace Content.Shared._Starlight.Admeme.MedTak;

// GridActive is handled by the DropPlatformVisualiserSystem instead of the generic visualiser.
[Serializable, NetSerializable]
public enum DropPlatformVisuals { Powered, BeaconActive, Charging, GridActive }

[Serializable, NetSerializable]
public enum DropPlatformLayers { PowerIndicator, BeaconIndicator, ChargingIndicator, Grid, SubGrid }
