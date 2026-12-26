namespace BladesOfTheDeccan.Core.Audio;

/// <summary>Typed acoustic event categories used by the stealth sound bus.</summary>
public enum AcousticEventKind
{
    /// <summary>A footstep.</summary>
    Footstep,
    /// <summary>Armor movement.</summary>
    Armor,
    /// <summary>A sword clash.</summary>
    SwordClash,
    /// <summary>A Toradar gunshot.</summary>
    ToradarGunshot,
    /// <summary>A Tutari horn call.</summary>
    TutariHorn,
    /// <summary>A mashal being extinguished.</summary>
    TorchExtinguished,
}
