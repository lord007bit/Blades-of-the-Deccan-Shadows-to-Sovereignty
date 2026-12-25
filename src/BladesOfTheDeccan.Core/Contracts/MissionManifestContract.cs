namespace BladesOfTheDeccan.Core.Contracts;

/// <summary>Immutable campaign manifest data for launch chapters and expansion slots.</summary>
/// <param name="Id">Stable mission identifier.</param>
/// <param name="ChapterNumber">One-based campaign chapter number.</param>
/// <param name="Era">Campaign era identifier.</param>
/// <param name="Title">Localized-or-stable mission title.</param>
/// <param name="IsLaunchChapter">Whether the chapter is in the initial two-chapter launch.</param>
/// <param name="IsExpansionSlot">Whether the chapter is reserved for a future expansion.</param>
public readonly record struct MissionManifestContract(
    string Id,
    int ChapterNumber,
    string Era,
    string Title,
    bool IsLaunchChapter,
    bool IsExpansionSlot
);
