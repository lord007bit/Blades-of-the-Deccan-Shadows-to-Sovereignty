namespace BladesOfTheDeccan.Core.Stealth;

using System.Numerics;

/// <summary>Engine-independent shadow query used by analytical lighting and sight tests.</summary>
public interface ILightOcclusionQuery
{
    /// <summary>Returns whether a solid occluder blocks the segment.</summary>
    /// <param name="start">Segment start in world metres.</param>
    /// <param name="destination">Segment end in world metres.</param>
    /// <returns>True when the segment is occluded.</returns>
    bool IsOccluded(Vector3 start, Vector3 destination);
}
