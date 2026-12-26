namespace BladesOfTheDeccan.Game.Data;

using Godot;

/// <summary>Godot resource for a Historical Codex reader entry.</summary>
[GlobalClass]
public partial class CodexEntryData : Resource
{
    [Export]
    public string Id { get; set; } = "rajgad_foothills";

    [Export]
    public string Title { get; set; } = "Rajgad Foothills";

    [Export]
    public string Category { get; set; } = "Geography";

    [Export]
    public string BodyLocalizationKey { get; set; } = "codex.rajgad_foothills";

    [Export]
    public string UnlockChapterId { get; set; } = "ch01_torna_rajgad";

    [Export]
    public bool IsInitiallyUnlocked { get; set; } = true;
}
