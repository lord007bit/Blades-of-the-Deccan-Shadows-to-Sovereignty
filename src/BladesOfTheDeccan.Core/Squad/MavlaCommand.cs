namespace BladesOfTheDeccan.Core.Squad;

/// <summary>Deterministic tactical commands available to the four-unit Mavla squad.</summary>
public enum MavlaCommand
{
    /// <summary>Anchor a narrow defensive formation at a chokepoint.</summary>
    HoldChokepoint,
    /// <summary>Split into lateral vectors and pressure a rear arc.</summary>
    FlankAmbush,
    /// <summary>Focus a coordinated ranged salvo on a target zone.</summary>
    Volley,
    /// <summary>Follow at low profile with cover discipline and hold-fire.</summary>
    ShadowStealth,
}
