namespace BladesOfTheDeccan.Core.Narrative;

/// <summary>Reactive diegetic bark priority levels.</summary>
public enum BarkPriority
{
    /// <summary>Ambient squad chatter.</summary>
    Ambient = 0,

    /// <summary>Tactical squad information.</summary>
    Tactical = 1,

    /// <summary>Urgent combat warning.</summary>
    Urgent = 2,

    /// <summary>Critical rally or emergency warning.</summary>
    Critical = 3,
}
