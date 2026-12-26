namespace BladesOfTheDeccan.Core.Cinematic;

using System.Numerics;

/// <summary>Value-type cinematic sample for engine adapters.</summary>
/// <param name="CameraPosition">Interpolated rail/crane position.</param>
/// <param name="CameraTarget">Interpolated look-at target.</param>
/// <param name="DepthOfField">Depth-of-field blur amount.</param>
/// <param name="Letterbox">Letterbox transition amount from zero through one.</param>
/// <param name="ShotIndex">Active shot index.</param>
/// <param name="IsComplete">Whether the timeline reached its end.</param>
public readonly record struct CinematicFrame(
    Vector3 CameraPosition,
    Vector3 CameraTarget,
    float DepthOfField,
    float Letterbox,
    int ShotIndex,
    bool IsComplete
);
