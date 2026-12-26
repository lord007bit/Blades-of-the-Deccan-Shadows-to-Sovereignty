namespace BladesOfTheDeccan.Core.Stealth;

/// <summary>Identifies an analytical light source without referencing Godot.</summary>
public enum LightSourceKind
{
    /// <summary>Directional sunlight.</summary>
    Sun,
    /// <summary>Directional moonlight.</summary>
    Moon,
    /// <summary>Point light corresponding to a Godot OmniLight3D torch.</summary>
    OmniTorch,
}
