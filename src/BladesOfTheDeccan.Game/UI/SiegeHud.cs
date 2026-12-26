namespace BladesOfTheDeccan.Game.UI;

using System;
using System.Globalization;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Crowd;
using BladesOfTheDeccan.Core.Squad;
using Godot;

/// <summary>Pure C# siege command, squad, tier, order, and controls HUD.</summary>
public partial class SiegeHud : CanvasLayer
{
    private Label? _commandLabel;
    private Label? _squadLabel;
    private Label? _tierLabel;
    private Label? _orderLabel;
    private Label? _controlsLabel;
    private double _updateRemaining;
    private CrowdSnapshot _crowd;
    private MavlaSquadSnapshot _squad;
    private CombatSnapshot _player;
    private int _weaponIndex;
    private int _tokenCount;

    /// <summary>Raised by the siege reset button.</summary>
    public Action? ResetRequested { get; set; }

    /// <summary>Raised by the 120-fighter preset button.</summary>
    public Action? Preset120Requested { get; set; }

    /// <summary>Raised by the 180-fighter preset button.</summary>
    public Action? Preset180Requested { get; set; }

    /// <summary>Raised by the tier-bounds button.</summary>
    public Action? TierDebugRequested { get; set; }

    /// <summary>Raised by the weapon cycling button.</summary>
    public Action? WeaponRequested { get; set; }

    /// <summary>Raised by the Streamlined Guard button.</summary>
    public Action? GuardRequested { get; set; }

    /// <summary>Gets the current command text for accessibility and smoke tests.</summary>
    public string CommandText => _commandLabel?.Text ?? string.Empty;

    /// <summary>Gets the current squad/tier/order text for smoke tests.</summary>
    public string StatusText => (_squadLabel?.Text ?? string.Empty) + (_tierLabel?.Text ?? string.Empty) + (_orderLabel?.Text ?? string.Empty);

    /// <summary>Gets the cross-device controls legend.</summary>
    public string ControlsText => _controlsLabel?.Text ?? string.Empty;

    /// <summary>Updates all HUD values from engine-independent snapshots.</summary>
    public void UpdateState(
        CrowdSnapshot crowd,
        MavlaSquadSnapshot squad,
        CombatSnapshot player,
        int weaponIndex,
        int tokenCount
    )
    {
        _crowd = crowd;
        _squad = squad;
        _player = player;
        _weaponIndex = weaponIndex;
        _tokenCount = tokenCount;
        UpdateText();
    }

    public override void _Ready()
    {
        Layer = 8;
        var root = new Control
        {
            Name = "SiegeHudRoot",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var panel = new PanelContainer
        {
            Name = "SiegeCommandPanel",
            Position = new Vector2(18.0f, 18.0f),
            CustomMinimumSize = new Vector2(650.0f, 250.0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        var style = new StyleBoxFlat { BgColor = new Color(0.025f, 0.035f, 0.055f, 0.88f) };
        style.SetBorderWidthAll(1);
        style.BorderColor = new Color(0.85f, 0.52f, 0.12f);
        panel.AddThemeStyleboxOverride("panel", style);
        root.AddChild(panel);
        var rows = new VBoxContainer();
        panel.AddChild(rows);
        _commandLabel = AddRow(rows, "ACTIVE COMMAND");
        _squadLabel = AddRow(rows, "SQUAD");
        _tierLabel = AddRow(rows, "TIERS");
        _orderLabel = AddRow(rows, "ORDER");
        _controlsLabel = AddRow(rows, ControlsReferenceText);
        AddButton(root, "ResetSiegeButton", "7 Reset siege", new Vector2(18.0f, 282.0f), () => ResetRequested?.Invoke());
        AddButton(root, "Preset120Button", "120 fighters", new Vector2(190.0f, 282.0f), () => Preset120Requested?.Invoke());
        AddButton(root, "Preset180Button", "180+ fighters", new Vector2(350.0f, 282.0f), () => Preset180Requested?.Invoke());
        AddButton(root, "TierDebugButton", "9 Tier bounds", new Vector2(510.0f, 282.0f), () => TierDebugRequested?.Invoke());
        AddButton(root, "WeaponButton", "B Weapon", new Vector2(18.0f, 330.0f), () => WeaponRequested?.Invoke());
        AddButton(root, "GuardButton", "T Streamlined Guard", new Vector2(190.0f, 330.0f), () => GuardRequested?.Invoke());
        UpdateText();
    }

    public override void _Process(double delta)
    {
        _updateRemaining -= delta;
        if (_updateRemaining > 0.0)
        {
            return;
        }

        _updateRemaining = 0.10;
        UpdateText();
    }

    private static Label AddRow(VBoxContainer rows, string text)
    {
        var label = new Label
        {
            Text = text,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeColorOverride("font_color", new Color(0.96f, 0.88f, 0.72f));
        label.AddThemeFontSizeOverride("font_size", 16);
        rows.AddChild(label);
        return label;
    }

    private static void AddButton(Control root, string name, string text, Vector2 position, Action pressed)
    {
        var button = new Button
        {
            Name = name,
            Text = text,
            Position = position,
            CustomMinimumSize = new Vector2(160.0f, 38.0f),
        };
        button.Pressed += () => pressed();
        root.AddChild(button);
    }

    private void UpdateText()
    {
        Label? commandLabel = _commandLabel;
        Label? squadLabel = _squadLabel;
        Label? tierLabel = _tierLabel;
        Label? orderLabel = _orderLabel;
        Label? controlsLabel = _controlsLabel;
        if (commandLabel is null || squadLabel is null || tierLabel is null || orderLabel is null || controlsLabel is null)
        {
            return;
        }

        commandLabel.Text = "ACTIVE COMMAND  " + _squad.Command.ToString().ToUpperInvariant()
            + (_squad.HoldFire ? "  |  HOLD FIRE" : string.Empty);
        squadLabel.Text = $"SQUAD  4 Mavla  |  HP {(_player.Health).ToString("0", CultureInfo.InvariantCulture)}"
            + $"  |  weapon {(_weaponIndex + 1)}/4  |  attack tokens {_tokenCount}";
        tierLabel.Text = $"TIERS  A={_crowd.TierACount}/20  B={_crowd.TierBCount}  C={_crowd.TierCCount}"
            + $"  |  reserve={_crowd.ReserveCount}  |  promotions={_crowd.TierAPromotions} demotions={_crowd.TierADemotions}";
        orderLabel.Text = $"ORDER  anchor=({_squad.Anchor.X:0},{_squad.Anchor.Z:0})"
            + $"  zone=({_squad.TargetZone.X:0},{_squad.TargetZone.Z:0})  salvos={_squad.SalvoCount}";
        controlsLabel.Text = ControlsReferenceText;
    }

    private const string ControlsReferenceText =
        "MOUSE+KB / GAMEPAD  WASD/left stick move; Q/E/R/F or mouse/X/Y attacks; Z/C/X/V or LB/RB guard\n"
        + "1 Hold Chokepoint  4 Flank/Ambush  5 Volley  6 Shadow Stealth\n"
        + "7 Reset Siege  8 120/180+ preset  9 Tier bounds  B weapon  T Streamlined Guard  F3 telemetry";
}
