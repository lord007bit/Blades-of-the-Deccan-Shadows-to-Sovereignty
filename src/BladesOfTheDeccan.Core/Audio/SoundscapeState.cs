namespace BladesOfTheDeccan.Core.Audio;

/// <summary>Adaptive soundscape states used by Core and Godot audio bridges.</summary>
public enum SoundscapeState
{
    /// <summary>Quiet war-camp ambience.</summary>
    CampAmbience = 0,

    /// <summary>Heightened stealth tension.</summary>
    StealthTension = 1,

    /// <summary>Active skirmish music.</summary>
    Skirmish = 2,

    /// <summary>Large-scale siege rally.</summary>
    SiegeRally = 3,

    /// <summary>Victory debrief resolution.</summary>
    VictoryDebrief = 4,
}
