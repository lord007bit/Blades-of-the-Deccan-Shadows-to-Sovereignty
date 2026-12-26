namespace BladesOfTheDeccan.Core.Audio;

using System.Runtime.InteropServices;

/// <summary>Deterministic musical cue trigger payload.</summary>
/// <param name="Instrument">Triggered instrument.</param>
/// <param name="State">State at trigger time.</param>
/// <param name="TimeSeconds">Simulation time.</param>
/// <param name="Intensity">Current soundscape intensity.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct SoundscapeCue(
    SoundscapeInstrument Instrument,
    SoundscapeState State,
    float TimeSeconds,
    float Intensity
);
