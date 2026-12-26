namespace BladesOfTheDeccan.Core.Crowd;

/// <summary>Synchronized animation/clip phase for instanced crowd fighters.</summary>
public enum CrowdClipPhase
{
    /// <summary>Static or interpolated idle pose.</summary>
    Idle,
    /// <summary>Combat or skirmish animation cycle.</summary>
    Combat,
    /// <summary>Lane-transition animation cycle.</summary>
    LaneTransition,
    /// <summary>Dormant reserve pose; the instance remains in its pool.</summary>
    Reserve,
}
