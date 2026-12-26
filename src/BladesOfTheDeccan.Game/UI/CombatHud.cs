namespace BladesOfTheDeccan.Game.UI;

using System;
using System.Globalization;
using BladesOfTheDeccan.Core.Combat;
using BladesOfTheDeccan.Core.Contracts;
using Godot;

/// <summary>Lightweight combat HUD with no physics-frame allocation.</summary>
public partial class CombatHud : Control
{
    private const float MaxHealth = 100.0f;
    private CombatSnapshot _player;
    private CombatSnapshot _target;
    private CombatTelegraph _telegraph;
    private bool _hasTelegraph;
    private Label? _playerText;
    private Label? _targetText;
    private Label? _telegraphText;
    private Label? _hitstopText;
    private double _textRemaining;

    /// <summary>Updates value-type combat presentation state.</summary>
    public void UpdateState(
        CombatSnapshot player,
        CombatSnapshot target,
        CombatTelegraph telegraph,
        bool hasTelegraph,
        float hitstopSeconds
    )
    {
        _player = player;
        _target = target;
        _telegraph = telegraph;
        _hasTelegraph = hasTelegraph;
        HitstopRemainingSeconds = hitstopSeconds;
        QueueRedraw();
    }

    /// <summary>Gets the current hitstop duration for tests and camera feedback.</summary>
    public float HitstopRemainingSeconds { get; private set; }

    /// <summary>Gets the selected reticle direction.</summary>
    public CombatDirection ReticleDirection => _player.IsBlocking ? _player.Direction : CombatDirection.None;

    /// <summary>Gets the current telegraph color.</summary>
    public Color TelegraphColor => GetTelegraphColor(_telegraph.Kind, _hasTelegraph);

    public override void _Ready()
    {
        Name = "CombatHud";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _playerText = NewLabel("PlayerVitals", new Vector2(24.0f, 62.0f));
        _targetText = NewLabel("TargetVitals", new Vector2(24.0f, 62.0f));
        _telegraphText = NewLabel("TelegraphReadout", new Vector2(24.0f, 92.0f));
        _hitstopText = NewLabel("HitstopReadout", new Vector2(24.0f, 122.0f));
        AddChild(_playerText);
        AddChild(_targetText);
        AddChild(_telegraphText);
        AddChild(_hitstopText);
        _telegraphText.HorizontalAlignment = HorizontalAlignment.Center;
        _hitstopText.HorizontalAlignment = HorizontalAlignment.Center;
        UpdateText();
    }

    public override void _Process(double delta)
    {
        _textRemaining -= delta;
        if (_textRemaining <= 0.0)
        {
            _textRemaining = 0.10;
            UpdateText();
        }
    }

    public override void _Draw()
    {
        Vector2 size = Size;
        if (size.X <= 0.0f || size.Y <= 0.0f)
        {
            return;
        }

        DrawBar(new Rect2(24.0f, 24.0f, 300.0f, 18.0f), _player.Health / MaxHealth, new Color(0.20f, 0.80f, 0.35f));
        DrawBar(new Rect2(24.0f, 46.0f, 300.0f, 8.0f), _player.Posture / MathF.Max(1.0f, _player.MaxPosture), new Color(0.95f, 0.65f, 0.15f));
        float targetX = size.X - 324.0f;
        DrawBar(new Rect2(targetX, 24.0f, 300.0f, 18.0f), _target.Health / MaxHealth, new Color(0.90f, 0.25f, 0.20f));
        DrawBar(new Rect2(targetX, 46.0f, 300.0f, 8.0f), _target.Posture / MathF.Max(1.0f, _target.MaxPosture), new Color(0.95f, 0.65f, 0.15f));
        if (_target.Phase == CombatPhase.PostureBroken)
        {
            DrawRect(new Rect2(targetX - 4.0f, 20.0f, 308.0f, 38.0f), new Color(1.0f, 0.85f, 0.20f, 0.35f), false, 2.0f);
        }

        DrawReticle(new Vector2(size.X * 0.5f, size.Y - 104.0f));
        if (_hasTelegraph)
        {
            Color color = GetTelegraphColor(_telegraph.Kind, true);
            DrawRect(new Rect2(size.X * 0.5f - 150.0f, 18.0f, 300.0f, 8.0f), color, true);
        }

        if (HitstopRemainingSeconds > 0.0f)
        {
            DrawRect(new Rect2(Vector2.Zero, size), new Color(0.85f, 0.90f, 1.0f, 0.08f), true);
        }
    }

    private void DrawBar(Rect2 bounds, float value, Color color)
    {
        DrawRect(bounds, new Color(0.03f, 0.03f, 0.04f, 0.85f), true);
        float clamped = MathF.Clamp(value, 0.0f, 1.0f);
        if (clamped > 0.0f)
        {
            DrawRect(new Rect2(bounds.Position, new Vector2(bounds.Size.X * clamped, bounds.Size.Y)), color, true);
        }

        DrawRect(bounds, new Color(0.75f, 0.75f, 0.80f, 0.8f), false, 1.0f);
    }

    private void DrawReticle(Vector2 center)
    {
        DrawArc(center, 48.0f, 0.0f, MathF.Tau, 48, new Color(0.75f, 0.75f, 0.80f, 0.65f), 2.0f);
        DrawDirection(center, new Vector2(-1.0f, 0.0f), CombatDirection.Left);
        DrawDirection(center, new Vector2(1.0f, 0.0f), CombatDirection.Right);
        DrawDirection(center, new Vector2(0.0f, -1.0f), CombatDirection.Overhead);
        DrawDirection(center, new Vector2(0.0f, 1.0f), CombatDirection.Thrust);
    }

    private void DrawDirection(Vector2 center, Vector2 direction, CombatDirection value)
    {
        bool active = ReticleDirection == value;
        Color color = active ? new Color(1.0f, 0.82f, 0.20f) : new Color(0.55f, 0.58f, 0.65f, 0.75f);
        Vector2 start = center + direction * 58.0f;
        Vector2 end = center + direction * 76.0f;
        DrawLine(start, end, color, active ? 5.0f : 3.0f);
    }

    private void UpdateText()
    {
        if (_playerText is not null)
        {
            _playerText.Text = "PLAYER  HP " + _player.Health.ToString("0", CultureInfo.InvariantCulture)
                + "  POSTURE " + (_player.Posture / MathF.Max(1.0f, _player.MaxPosture)).ToString("0%", CultureInfo.InvariantCulture);
            _playerText.Position = new Vector2(24.0f, 62.0f);
        }

        if (_targetText is not null)
        {
            _targetText.Text = "TARGET  HP " + _target.Health.ToString("0", CultureInfo.InvariantCulture)
                + "  POSTURE " + (_target.Posture / MathF.Max(1.0f, _target.MaxPosture)).ToString("0%", CultureInfo.InvariantCulture)
                + (_target.Phase == CombatPhase.PostureBroken ? "  VULNERABLE" : string.Empty);
            _targetText.Position = new Vector2(MathF.Max(24.0f, Size.X - 390.0f), 62.0f);
        }

        if (_telegraphText is not null)
        {
            _telegraphText.Text = !_hasTelegraph ? string.Empty
                : _telegraph.Kind == TelegraphKind.RedUnblockable ? "RED — UNBLOCKABLE"
                : _telegraph.Kind == TelegraphKind.GoldParryable ? "GOLD — PARRYABLE"
                : "BLOCKABLE";
            _telegraphText.Position = new Vector2(MathF.Max(24.0f, Size.X * 0.5f - 150.0f), 92.0f);
            _telegraphText.AddThemeColorOverride("font_color", TelegraphColor);
        }

        if (_hitstopText is not null)
        {
            _hitstopText.Text = HitstopRemainingSeconds > 0.0f ? "HITSTOP" : string.Empty;
            _hitstopText.Position = new Vector2(MathF.Max(24.0f, Size.X * 0.5f - 80.0f), Size.Y - 150.0f);
        }
    }

    private static Label NewLabel(string name, Vector2 position)
    {
        return new Label
        {
            Name = name,
            Position = position,
            MouseFilter = MouseFilterEnum.Ignore,
        };
    }

    private static Color GetTelegraphColor(TelegraphKind kind, bool hasTelegraph)
    {
        if (!hasTelegraph)
        {
            return Colors.White;
        }

        return kind switch
        {
            TelegraphKind.RedUnblockable => new Color(1.0f, 0.12f, 0.08f),
            TelegraphKind.GoldParryable => new Color(1.0f, 0.78f, 0.12f),
            _ => new Color(0.80f, 0.85f, 0.95f),
        };
    }
}
