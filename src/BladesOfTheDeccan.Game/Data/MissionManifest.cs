namespace BladesOfTheDeccan.Game.Data;

using System;
using Godot;

/// <summary>Godot resource for a chapter/era metadata slot.</summary>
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
    public string EraId { get; set; } = "era1_foundations";

    [Export]
    public string Title { get; set; } = "Torna & Rajgad";

    [Export]
    public bool IsLaunchChapter { get; set; } = true;

    [Export]
    public bool IsExpansionSlot { get; set; } = false;

    [Export]
    public bool IsContentAvailable { get; set; } = true;

    [Export]
    public string HubId { get; set; } = "rajgad_foothills_war_camp";

    [Export]
    public string[] EntryRouteIds { get; set; } = Array.Empty<string>();
}
