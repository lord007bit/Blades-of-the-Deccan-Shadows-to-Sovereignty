namespace BladesOfTheDeccan.Core.Stealth;

using System.Numerics;

/// <summary>Engine-independent shadow query used by analytical lighting and sight tests.</summary>
public interface ILightOcclusionQuery
{
    /// <summary>Returns whether a solid occluder blocks the segment.</summary>
    /// <param name="from">Segment start in world metres.</param>
    /// <param name="to">Segment end in world metres.</param>
    /// <returns>True when the segment is occluded.</returns>
    bool IsOccluded(Vector3 from, Vector3 to);
}
