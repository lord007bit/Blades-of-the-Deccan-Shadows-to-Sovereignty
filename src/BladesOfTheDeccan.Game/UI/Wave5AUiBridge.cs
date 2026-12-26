namespace BladesOfTheDeccan.Game.UI;

using System;
using BladesOfTheDeccan.Core.Codex;
using BladesOfTheDeccan.Core.Narrative;
using Godot;

/// <summary>Pure C# subtitle, spatial/HUD bark, and Codex reader bridge.</summary>
public partial class Wave5AUiBridge : Node
{
    private readonly SubtitleController _subtitles = new(SubtitleController.CreateDefaultCues());
    private readonly MavlaBarkController _barks = new(MavlaBarkController.CreateDefaultBarks());
    private readonly CodexTracker _codex = new(CodexCatalog.CreateDefaults());
    private readonly SubtitleLocalizationCatalog _localization = SubtitleLocalizationCatalog.CreateDefaults();
    private readonly SubtitleCue[] _dueBuffer = new SubtitleCue[16];
    private CanvasLayer? _hudLayer;
    private PanelContainer? _subtitlePanel;
    private PanelContainer? _codexPanel;
    private Label? _speakerLabel;
    private Label? _subtitleLabel;
    private Label? _barkLabel;
    private Label? _codexTitle;
    private RichTextLabel? _codexBody;
    private Button? _codexCloseButton;
    private Label3D? _spatialBark;
    private FontFile? _font;
    private Viewport? _viewport;
    private DiegeticBark? _displayedBark;
    private SubtitleLanguage _language = SubtitleLanguage.English;
    private string _lastSubtitleKey = string.Empty;
    private string _lastSpeaker = string.Empty;
    private float _manualSubtitleRemaining;
    private bool _subtitlesEnabled = true;
    private bool _viewportSubscribed;

    /// <summary>Gets the Core subtitle scheduler.</summary>
    public SubtitleController Subtitles => _subtitles;

    /// <summary>Gets the Core bark controller.</summary>
    public MavlaBarkController Barks => _barks;

    /// <summary>Gets the Core Codex tracker.</summary>
    public CodexTracker Codex => _codex;

    /// <summary>Gets the current subtitle language.</summary>
    public SubtitleLanguage CurrentLanguage => _language;

    /// <summary>Gets the subtitle panel for smoke tests and scene authors.</summary>
    public PanelContainer? SubtitlePanel => _subtitlePanel;

    /// <summary>Gets the Codex panel for smoke tests and scene authors.</summary>
    public PanelContainer? CodexPanel => _codexPanel;

    /// <summary>Gets the reusable spatial bark label.</summary>
    public Label3D? SpatialBark => _spatialBark;

    public override void _Ready()
    {
        _viewport = GetViewport();
        if (_viewport is not null)
        {
            _viewport.SizeChanged += OnViewportSizeChanged;
            _viewportSubscribed = true;
        }

        _font = GD.Load<FontFile>("res://assets/fonts/NotoSansDevanagari-Regular.ttf")
            ?? throw new InvalidOperationException("The Noto Sans Devanagari font is required.");
        BuildUi();
    }

    /// <summary>Shows a localized subtitle line with a speaker tag.</summary>
    /// <param name="localizationKey">Stable subtitle key.</param>
    /// <param name="speakerTag">Speaker tag.</param>
    public void ShowSubtitle(string localizationKey, string speakerTag)
    {
        _lastSubtitleKey = localizationKey ?? string.Empty;
        _lastSpeaker = speakerTag ?? string.Empty;
        _manualSubtitleRemaining = 4.0f;
        RefreshSubtitle();
    }

    /// <summary>Shows a Core subtitle cue.</summary>
    /// <param name="cue">Cue to display.</param>
    public void ShowSubtitle(SubtitleCue cue)
    {
        ArgumentNullException.ThrowIfNull(cue);
        ShowSubtitle(cue.LocalizationKey, cue.SpeakerTag);
    }

    /// <summary>Requests a reactive bark and optionally places its spatial label.</summary>
    /// <param name="barkId">Stable bark identifier.</param>
    /// <param name="worldPosition">Optional world-space HUD anchor.</param>
    /// <returns>The Core request result.</returns>
    public BarkRequestResult ShowBark(string barkId, Vector3? worldPosition = null)
    {
        BarkRequestResult result = _barks.Request(barkId);
        if (result != BarkRequestResult.Played || _barks.ActiveBark is not { } bark)
        {
            return result;
        }

        _displayedBark = bark;
        if (_barkLabel is not null)
        {
            _barkLabel.Text = $"{bark.SpeakerTag}: {_localization.Resolve(bark.LocalizationKey, _language)}";
        }

        if (_spatialBark is not null)
        {
            _spatialBark.Text = _localization.Resolve(bark.LocalizationKey, _language);
            _spatialBark.Visible = worldPosition.HasValue;
            if (worldPosition.HasValue)
            {
                _spatialBark.Position = worldPosition.Value;
            }
        }

        return result;
    }

    /// <summary>Requests a bark anchored in the 3D scene.</summary>
    /// <param name="barkId">Stable bark identifier.</param>
    /// <param name="worldPosition">World-space anchor.</param>
    /// <returns>The Core request result.</returns>
    public BarkRequestResult ShowSpatialBark(string barkId, Vector3 worldPosition) => ShowBark(barkId, worldPosition);

    /// <summary>Opens a unlocked Codex entry and marks it read.</summary>
    /// <param name="entryId">Stable Codex entry identifier.</param>
    /// <returns>True when the reader opened.</returns>
    public bool OpenCodex(string entryId)
    {
        HistoricalCodexEntry? entry = _codex.Catalog.Find(entryId);
        if (entry is null || !_codex.IsUnlocked(entryId))
        {
            return false;
        }

        if (_codexTitle is not null)
        {
            _codexTitle.Text = entry.Title;
        }

        if (_codexBody is not null)
        {
            _codexBody.Text = _localization.Resolve(entry.BodyLocalizationKey, _language);
        }

        _codex.MarkRead(entryId);
        if (_codexPanel is not null)
        {
            _codexPanel.Visible = true;
        }

        return true;
    }

    /// <summary>Closes the Codex reader.</summary>
    public void CloseCodex()
    {
        if (_codexPanel is not null)
        {
            _codexPanel.Visible = false;
        }
    }

    /// <summary>Changes subtitle and bark language without changing localization keys.</summary>
    /// <param name="language">Requested language.</param>
    public void SetLanguage(SubtitleLanguage language)
    {
        _language = language;
        RefreshSubtitle();
        if (_displayedBark is not null && _barkLabel is not null)
        {
            _barkLabel.Text = $"{_displayedBark.SpeakerTag}: {_localization.Resolve(_displayedBark.LocalizationKey, _language)}";
        }

        if (_spatialBark is not null && _displayedBark is not null)
        {
            _spatialBark.Text = _localization.Resolve(_displayedBark.LocalizationKey, _language);
        }
    }

    /// <summary>Enables or disables subtitle presentation.</summary>
    /// <param name="enabled">Whether subtitles are visible.</param>
    public void SetSubtitlesEnabled(bool enabled)
    {
        _subtitlesEnabled = enabled;
        RefreshSubtitle();
    }

    public override void _Process(double delta)
    {
        Advance((float)delta);
    }

    public override void _PhysicsProcess(double delta)
    {
        // Presentation is advanced in _Process; physics deliberately performs no work or allocation.
        _ = delta;
    }

    /// <summary>Advances subtitle and bark schedulers using caller-owned buffers.</summary>
    /// <param name="deltaSeconds">Elapsed seconds.</param>
    public void Advance(float deltaSeconds)
    {
        _subtitles.Advance(deltaSeconds);
        _barks.Advance(deltaSeconds);
        _manualSubtitleRemaining = MathF.Max(0.0f, _manualSubtitleRemaining - deltaSeconds);
        int count = _subtitles.DrainDue(_dueBuffer);
        for (int index = 0; index < count; index++)
        {
            ShowSubtitle(_dueBuffer[index]);
        }

        DiegeticBark? active = _barks.ActiveBark;
        if (!ReferenceEquals(active, _displayedBark))
        {
            _displayedBark = active;
            if (active is null)
            {
                if (_barkLabel is not null)
                {
                    _barkLabel.Text = string.Empty;
                }

                if (_spatialBark is not null)
                {
                    _spatialBark.Visible = false;
                }
            }
            else if (_barkLabel is not null)
            {
                _barkLabel.Text = $"{active.SpeakerTag}: {_localization.Resolve(active.LocalizationKey, _language)}";
            }
        }

        if (_manualSubtitleRemaining <= 0.0f && _subtitles.ActiveCue is null)
        {
            if (_subtitlePanel is not null)
            {
                _subtitlePanel.Visible = false;
            }
        }
    }

    public override void _ExitTree()
    {
        if (_codexCloseButton is not null && GodotObject.IsInstanceValid(_codexCloseButton))
        {
            _codexCloseButton.Pressed -= OnCloseCodex;
        }

        if (_viewportSubscribed && _viewport is not null && GodotObject.IsInstanceValid(_viewport))
        {
            _viewport.SizeChanged -= OnViewportSizeChanged;
        }

        _viewportSubscribed = false;
        _viewport = null;
        _displayedBark = null;
        base._ExitTree();
    }

    private void BuildUi()
    {
        _hudLayer = new CanvasLayer { Name = "Wave5AHud", Layer = 12 };
        AddChild(_hudLayer);
        var root = new Control
        {
            Name = "Wave5AUIRoot",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _hudLayer.AddChild(root);
        BuildSubtitleUi(root);
        BuildCodexUi(root);
        BuildSpatialBark();
        LayoutPanels();
    }

    private void BuildSubtitleUi(Control root)
    {
        _subtitlePanel = new PanelContainer
        {
            Name = "SubtitlePanel",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        _subtitlePanel.AddThemeStyleboxOverride("panel", MakePanelStyle());
        root.AddChild(_subtitlePanel);
        var subtitleBox = new VBoxContainer { Name = "SubtitleBox" };
        _subtitlePanel.AddChild(subtitleBox);
        _speakerLabel = MakeLabel("SpeakerTag", 22);
        _subtitleLabel = MakeLabel("SubtitleLine", 30);
        _subtitleLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        subtitleBox.AddChild(_speakerLabel);
        subtitleBox.AddChild(_subtitleLabel);
        _barkLabel = MakeLabel("MavlaBark", 24);
        _barkLabel.Position = new Vector2(24.0f, 24.0f);
        root.AddChild(_barkLabel);
    }

    private void BuildCodexUi(Control root)
    {
        _codexPanel = new PanelContainer { Name = "CodexReaderPanel", Visible = false };
        _codexPanel.AddThemeStyleboxOverride("panel", MakePanelStyle());
        root.AddChild(_codexPanel);
        var codexBox = new VBoxContainer { Name = "CodexBox" };
        _codexPanel.AddChild(codexBox);
        _codexTitle = MakeLabel("CodexTitle", 30);
        codexBox.AddChild(_codexTitle);
        _codexBody = new RichTextLabel
        {
            Name = "CodexBody",
            BbcodeEnabled = false,
            FitContent = true,
            CustomMinimumSize = new Vector2(720.0f, 260.0f),
        };
        _codexBody.AddThemeFontOverride("normal_font", _font);
        _codexBody.AddThemeFontSizeOverride("normal_font_size", 24);
        codexBox.AddChild(_codexBody);
        _codexCloseButton = new Button { Name = "CloseCodex", Text = "Close Codex" };
        _codexCloseButton.Pressed += OnCloseCodex;
        codexBox.AddChild(_codexCloseButton);
    }

    private void BuildSpatialBark()
    {
        _spatialBark = new Label3D
        {
            Name = "SpatialMavlaBark",
            Font = _font,
            FontSize = 32,
            PixelSize = 0.003f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FixedSize = true,
            NoDepthTest = false,
            Modulate = new Color(1.0f, 0.82f, 0.35f),
            Visible = false,
        };
        AddChild(_spatialBark);
    }

    private Label MakeLabel(string name, int fontSize)
    {
        var label = new Label
        {
            Name = name,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontOverride("font", _font);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 4);
        return label;
    }

    private static StyleBoxFlat MakePanelStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.025f, 0.030f, 0.045f, 0.92f),
            BorderColor = new Color(0.75f, 0.45f, 0.12f, 0.85f),
            ContentMarginLeft = 18.0f,
            ContentMarginRight = 18.0f,
            ContentMarginTop = 12.0f,
            ContentMarginBottom = 12.0f,
        };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(8);
        return style;
    }

    private void RefreshSubtitle()
    {
        if (_subtitlePanel is null || _subtitleLabel is null || _speakerLabel is null)
        {
            return;
        }

        bool visible = _subtitlesEnabled && !string.IsNullOrEmpty(_lastSubtitleKey);
        _subtitlePanel.Visible = visible;
        _speakerLabel.Text = _lastSpeaker;
        _subtitleLabel.Text = _localization.Resolve(_lastSubtitleKey, _language);
    }

    private void LayoutPanels()
    {
        Vector2 viewport = _viewport?.GetVisibleRect().Size ?? new Vector2(1920.0f, 1080.0f);
        if (_subtitlePanel is not null)
        {
            _subtitlePanel.Position = new Vector2(24.0f, MathF.Max(24.0f, viewport.Y - 190.0f));
            _subtitlePanel.Size = new Vector2(MathF.Max(320.0f, viewport.X - 48.0f), 150.0f);
        }

        if (_codexPanel is not null)
        {
            _codexPanel.Position = new Vector2(MathF.Max(24.0f, (viewport.X - 800.0f) * 0.5f), MathF.Max(24.0f, (viewport.Y - 520.0f) * 0.5f));
            _codexPanel.Size = new Vector2(MathF.Min(800.0f, viewport.X - 48.0f), 520.0f);
        }
    }

    private void OnViewportSizeChanged() => LayoutPanels();

    private void OnCloseCodex() => CloseCodex();
}
