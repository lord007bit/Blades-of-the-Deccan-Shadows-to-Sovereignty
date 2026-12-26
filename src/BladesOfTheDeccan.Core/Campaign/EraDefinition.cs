namespace BladesOfTheDeccan.Core.Campaign;

/// <summary>Plug-and-play metadata for one campaign era.</summary>
/// <param name="Id">Stable era identifier.</param>
/// <param name="DisplayName">Human-readable era name.</param>
/// <param name="FirstChapterNumber">First one-based chapter slot in this era.</param>
/// <param name="LastChapterNumber">Last one-based chapter slot in this era.</param>
public readonly record struct EraDefinition(
    string Id,
    string DisplayName,
    int FirstChapterNumber,
    int LastChapterNumber
);
