namespace BladesOfTheDeccan.Game.Wave3;

using System;
using Godot;

/// <summary>Minimal stealth HUD, contextual prompt, and cross-device controls reference.</summary>
public partial class FortHud : CanvasLayer
{
    private Label? _routeLabel;
    private Label? _stealthLabel;
    private Label? _promptLabel;
    private Label? _combatLabel;
    private Label? _controlsLabel;
    private Control? _stealthGroup;
    private Control? _controlsPanel;

    /// <summary>Raised by the route reset button.</summary>
    public Action? ResetRequested { get; set; }

    /// <summary>Raised by the checkpoint button.</summary>
    public Action? CheckpointRequested { get; set; }

    /// <summary>Raised by the route-next button.</summary>
    public Action? RouteNextRequested { get; set; }

    /// <summary>Gets the current contextual prompt for tests and accessibility.</summary>
    public string PromptText => _promptLabel?.Text ?? string.Empty;

    /// <summary>Gets the controls reference text.</summary>
    public string ControlsText => _controlsLabel?.Text ?? string.Empty;

    /// <summary>Gets whether the controls reference is visible.</summary>
    public bool ControlsVisible => _controlsPanel?.Visible == true;

    public override void _Ready()
    {
        Layer = 7;
        var root = new Control
        {
            Name = "FortHudRoot",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        _stealthGroup = new Control
        {
            Name = "StealthGroup",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(_stealthGroup);
        _routeLabel = NewLabel("RouteLabel", "SAHYADRI FORT // WAVE 3B", new Vector2(24.0f, 24.0f), 24);
        _stealthLabel = NewLabel("StealthLabel", "Mashal: LIT | Exposure: 0% | Guards: unaware", new Vector2(24.0f, 62.0f), 18);
        _stealthGroup.AddChild(_routeLabel);
        _stealthGroup.AddChild(_stealthLabel);
        _combatLabel = NewLabel("CombatLabel", "WAVE 2 COMBAT // four weapons / Streamlined Guard", new Vector2(24.0f, 62.0f), 18);
        _combatLabel.Visible = false;
        root.AddChild(_combatLabel);
        _promptLabel = NewLabel("ContextPrompt", "Choose a route: vertical, cave, or frontal.", new Vector2(24.0f, 900.0f), 20);
        root.AddChild(_promptLabel);
        _controlsPanel = new PanelContainer
        {
            Name = "ControlsReference",
            Position = new Vector2(24.0f, 150.0f),
            CustomMinimumSize = new Vector2(780.0f, 390.0f),
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _controlsLabel = new Label
        {
            Name = "ControlsText",
            Text = ControlsReferenceText,
            Position = new Vector2(16.0f, 16.0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _controlsPanel.AddChild(_controlsLabel);
        root.AddChild(_controlsPanel);
        AddButton(root, "ResetRouteButton", "I  Reset route", new Vector2(24.0f, 820.0f), () => ResetRequested?.Invoke());
        AddButton(root, "CheckpointButton", "O  Next checkpoint", new Vector2(230.0f, 820.0f), () => CheckpointRequested?.Invoke());
        AddButton(root, "RouteNextButton", "N  Next route", new Vector2(460.0f, 820.0f), () => RouteNextRequested?.Invoke());
    }

    /// <summary>Updates route and checkpoint presentation.</summary>
    public void SetRoute(string name, string description, int checkpoint, int checkpointCount)
    {
        if (_routeLabel is not null)
        {
            _routeLabel.Text = $"ROUTE: {name}  |  Checkpoint {checkpoint + 1}/{checkpointCount}\n{description}";
        }
    }

    /// <summary>Updates the compact stealth state readout.</summary>
    public void SetStealth(string mashal, float exposure, int unaware, int suspicious, int alerted, bool monsoon)
    {
        if (_stealthLabel is not null)
        {
            _stealthLabel.Text = $"Mashal: {mashal} | Exposure: {exposure:P0} | Guards: {unaware} unaware / {suspicious} suspicious / {alerted} alerted | Monsoon: {(monsoon ? "ON" : "OFF")}";
        }
    }

    /// <summary>Sets the contextual interaction prompt.</summary>
    public void SetPrompt(string prompt)
    {
        if (_promptLabel is not null)
        {
            _promptLabel.Text = prompt;
        }
    }

    /// <summary>Switches between stealth and Wave 2 combat presentation.</summary>
    public void SetCombatVisible(bool combat)
    {
        if (_stealthGroup is not null)
        {
            _stealthGroup.Visible = !combat;
        }

        if (_combatLabel is not null)
        {
            _combatLabel.Visible = combat;
        }

        if (_promptLabel is not null)
        {
            _promptLabel.Visible = !combat;
        }
    }

    /// <summary>Toggles the Mouse+KB and Gamepad reference.</summary>
    public bool ToggleControls()
    {
        if (_controlsPanel is not null)
        {
            _controlsPanel.Visible = !_controlsPanel.Visible;
        }

        return ControlsVisible;
    }

    private static Label NewLabel(string name, string text, Vector2 position, int fontSize)
    {
        var label = new Label
        {
            Name = name,
            Text = text,
            Position = position,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }

    private static void AddButton(Control root, string name, string text, Vector2 position, Action pressed)
    {
        var button = new Button
        {
            Name = name,
            Text = text,
            Position = position,
            CustomMinimumSize = new Vector2(190.0f, 42.0f),
        };
        button.Pressed += () => pressed();
        root.AddChild(button);
    }

    private const string ControlsReferenceText =
        "MOUSE + KEYBOARD\n" +
        "WASD move | Mouse look | H interact | J climb | K mantle\n" +
        "L Wagh Nakh | U light/extinguish mashal | B next weapon\n" +
        "Q/E/R/F attacks | Z/C/X/V directional guard | Space parry\n" +
        "T Streamlined Guard | G lock-on | I reset route | O checkpoint\n" +
        "N next route | M monsoon preset | Y controls | F3 telemetry\n\n" +
        "GAMEPAD\n" +
        "Left stick move | Right stick look | A encounter/reset as mapped\n" +
        "X/Y attacks | LB/RB guard | B Streamlined Guard\n" +
        "Misc/Paddle buttons: interact, climb, mantle, takedown, mashal\n" +
        "Touchpad/Misc: route reset, checkpoint, next route, weather, controls";
}
