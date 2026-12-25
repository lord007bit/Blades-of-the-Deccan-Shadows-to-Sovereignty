namespace BladesOfTheDeccan.Core.Events;

/// <summary>A small immutable event payload for Core-level notifications.</summary>
/// <param name="Channel">Stable event channel name.</param>
/// <param name="SourceId">Identifier of the event source.</param>
/// <param name="Magnitude">Optional numeric event magnitude.</param>
public readonly record struct CoreEvent(string Channel, int SourceId, float Magnitude);
