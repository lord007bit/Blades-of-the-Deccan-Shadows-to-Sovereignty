namespace BladesOfTheDeccan.Core.Audio;

using System.Runtime.InteropServices;

/// <summary>Value-type soundscape state snapshot.</summary>
/// <param name="State">Current state.</param>
/// <param name="Intensity">Current intensity from zero through one.</param>
/// <param name="TargetIntensity">Target intensity from zero through one.</param>
/// <param name="Revision">Monotonically increasing transition revision.</param>
/// <param name="LastCue">Last triggered cue, or null.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct SoundscapeSnapshot(
    SoundscapeState State,
    float Intensity,
    float TargetIntensity,
    ulong Revision,
    SoundscapeCue? LastCue
);
