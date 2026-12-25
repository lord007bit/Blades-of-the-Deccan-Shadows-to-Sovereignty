namespace BladesOfTheDeccan.Game.Data;

using Godot;

[GlobalClass]
public partial class MissionManifest : Resource
{
    [Export]
    public string Id { get; set; } = "ch01_torna_rajgad";

    [Export]
    public int ChapterNumber { get; set; } = 1;

    [Export]
    public string Era { get; set; } = "Era1";

    [Export]
    public string Title { get; set; } = "Torna & Rajgad";

    [Export]
    public bool IsLaunchChapter { get; set; } = true;

    [Export]
    public bool IsExpansionSlot { get; set; } = false;
}
