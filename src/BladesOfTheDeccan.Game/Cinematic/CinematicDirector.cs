namespace BladesOfTheDeccan.Game.Cinematic;

using System;
using BladesOfTheDeccan.Core.Cinematic;
using BladesOfTheDeccan.Game.Audio;
using BladesOfTheDeccan.Game.UI;
using Godot;
using GodotEnvironment = Godot.Environment;

/// <summary>Pure C# in-engine cinematic director with no video-file dependency.</summary>
public partial class CinematicDirector : Node3D
{
    private const float WidescreenAspect = 2.39f;
    private readonly CinematicEvent[] _eventBuffer = new CinematicEvent[32];
    private Core.Cinematic.CinematicController? _controller;
    private Camera3D? _cinematicCamera;
    private CameraAttributesPractical? _cameraAttributes;
    private AnimationPlayer? _animationPlayer;
    private WorldEnvironment? _atmosphere;
    private CanvasLayer? _letterboxLayer;
    private ColorRect? _topBar;
    private ColorRect? _bottomBar;
    private Viewport? _viewport;
    private Vector3 _lastLookAt;
    private Vector2 _lastViewportSize;
    private float _lastLetterbox = -1.0f;
    private bool _viewportSubscribed;

    /// <summary>Gets or sets the camera driven along the cinematic rail.</summary>
    public Camera3D? CinematicCamera { get; set; }

    /// <summary>Gets or sets the gameplay camera used for the final handoff.</summary>
    public Camera3D? GameplayCamera { get; set; }

    /// <summary>Gets or sets the optional AnimationPlayer cue target.</summary>
    public AnimationPlayer? AnimationPlayer { get; set; }

    /// <summary>Gets or sets the atmospheric lighting hook.</summary>
    public WorldEnvironment? Atmosphere { get; set; }

    /// <summary>Gets or sets torch lights modulated by the current shot.</summary>
    public Light3D[] TorchLights { get; set; } = Array.Empty<Light3D>();

    /// <summary>Gets or sets the optional subtitle/bark/Codex bridge.</summary>
    public Wave5AUiBridge? UiBridge { get; set; }

    /// <summary>Gets or sets the optional adaptive soundscape bridge.</summary>
    public Wave5ASoundscapeController? Soundscape { get; set; }

    /// <summary>Gets or sets whether a minimal presentation is built when omitted.</summary>
    public bool AutoBuildPresentation { get; set; } = true;

    /// <summary>Gets or sets whether the default timeline starts on ready.</summary>
    public bool AutoPlay { get; set; }

    /// <summary>Gets whether the active timeline is playing.</summary>
    public bool IsPlaying => _controller?.IsPlaying == true;

    /// <summary>Gets whether the active timeline is paused.</summary>
    public bool IsPaused => _controller?.IsPaused == true;

    /// <summary>Gets the current timeline time.</summary>
    public float CurrentTime => _controller?.CurrentTime ?? 0.0f;

    public override void _Ready()
    {
        _viewport = GetViewport();
        if (_viewport is not null)
        {
            _viewport.SizeChanged += OnViewportSizeChanged;
            _viewportSubscribed = true;
            _lastViewportSize = _viewport.GetVisibleRect().Size;
        }

        if (AutoBuildPresentation)
        {
            BuildMissingPresentation();
        }

        _cinematicCamera ??= CinematicCamera;
        _animationPlayer ??= AnimationPlayer;
        _atmosphere ??= Atmosphere;
        if (_cinematicCamera is not null)
        {
            _cameraAttributes = new CameraAttributesPractical
            {
                DofBlurFarEnabled = true,
                DofBlurFarDistance = 8.0f,
                DofBlurFarTransition = 4.0f,
                DofBlurAmount = 0.05f,
            };
            _cinematicCamera.Attributes = _cameraAttributes;
        }

        BuildLetterbox();
        if (AutoPlay)
        {
            Play();
        }
    }

    /// <summary>Plays a caller-supplied Core timeline.</summary>
    /// <param name="timeline">Timeline to drive.</param>
    public void Play(CinematicTimeline timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        _controller = new Core.Cinematic.CinematicController(timeline);
        _controller.Play();
        if (_cinematicCamera is not null && GodotObject.IsInstanceValid(_cinematicCamera))
        {
            _cinematicCamera.Current = true;
        }

        SetLetterboxVisible(true);
        ApplyFrame(_controller.CurrentFrame);
        DrainEvents();
    }

    /// <summary>Plays the built-in procedural Rajgad timeline.</summary>
    public void Play() => Play(CinematicTimeline.CreateDefault());

    /// <summary>Pauses the active cinematic.</summary>
    public void Pause() => _controller?.Pause();

    /// <summary>Resumes the active cinematic.</summary>
    public void Resume() => _controller?.Resume();

    /// <summary>Skips to gameplay and performs the camera handoff.</summary>
    public void Skip()
    {
        if (_controller is null)
        {
            HandoffToGameplay();
            return;
        }

        _controller.Skip();
        DrainEvents();
        ApplyFrame(_controller.CurrentFrame);
        HandoffToGameplay();
    }

    /// <summary>Hands the viewport back to the untouched gameplay camera.</summary>
    public void HandoffToGameplay()
    {
        if (_cinematicCamera is not null && GodotObject.IsInstanceValid(_cinematicCamera))
        {
            _cinematicCamera.Current = false;
        }

        if (GameplayCamera is not null && GodotObject.IsInstanceValid(GameplayCamera))
        {
            GameplayCamera.Current = true;
        }

        SetLetterboxVisible(false);
    }

    public override void _Process(double delta)
    {
        if (_controller is null || !IsPlaying || IsPaused)
        {
            return;
        }

        _controller.Advance((float)delta);
        DrainEvents();
        ApplyFrame(_controller.CurrentFrame);
        if (!_controller.IsPlaying)
        {
            HandoffToGameplay();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey key || !key.Pressed || key.Echo)
        {
            return;
        }

        if (key.Keycode == Key.C)
        {
            Skip();
            GetViewport().SetInputAsHandled();
        }
        else if (key.Keycode == Key.P)
        {
            if (IsPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }

            GetViewport().SetInputAsHandled();
        }
    }

    public override void _ExitTree()
    {
        if (_viewportSubscribed
            && _viewport is not null
            && GodotObject.IsInstanceValid(_viewport))
        {
            _viewport.SizeChanged -= OnViewportSizeChanged;
        }

        _viewportSubscribed = false;
        _viewport = null;
        _controller = null;
        base._ExitTree();
    }

    private void BuildMissingPresentation()
    {
        if (CinematicCamera is null)
        {
            CinematicCamera = new Camera3D
            {
                Name = "CinematicCamera",
                Position = new Vector3(7.0f, 4.0f, 9.0f),
            };
            AddChild(CinematicCamera);
        }

        if (AnimationPlayer is null)
        {
            AnimationPlayer = new AnimationPlayer { Name = "CinematicAnimationPlayer" };
            AddChild(AnimationPlayer);
            var library = new AnimationLibrary();
            library.AddAnimation("arrival", new Animation { Length = 0.10f });
            library.AddAnimation("camp_reveal", new Animation { Length = 0.10f });
            AnimationPlayer.AddAnimationLibrary(string.Empty, library);
        }

        if (Atmosphere is null)
        {
            Atmosphere = new WorldEnvironment
            {
                Name = "CinematicAtmosphere",
                Environment = new GodotEnvironment
                {
                    BackgroundMode = GodotEnvironment.BGMode.Color,
                    BackgroundColor = new Color(0.035f, 0.045f, 0.065f),
                    AmbientLightSource = GodotEnvironment.AmbientSource.Color,
                    AmbientLightColor = new Color(0.35f, 0.40f, 0.50f),
                    AmbientLightEnergy = 0.55f,
                    FogEnabled = true,
                    FogLightColor = new Color(0.20f, 0.24f, 0.30f),
                    GlowEnabled = true,
                    GlowIntensity = 0.25f,
                },
            };
            AddChild(Atmosphere);
        }
    }

    private void BuildLetterbox()
    {
        if (_letterboxLayer is not null)
        {
            return;
        }

        _letterboxLayer = new CanvasLayer { Name = "CinematicLetterbox", Layer = 20 };
        AddChild(_letterboxLayer);
        _topBar = NewBar("LetterboxTop");
        _bottomBar = NewBar("LetterboxBottom");
        _letterboxLayer.AddChild(_topBar);
        _letterboxLayer.AddChild(_bottomBar);
        SetLetterboxVisible(false);
        UpdateLetterbox(0.0f);
    }

    private static ColorRect NewBar(string name) => new()
    {
        Name = name,
        Color = Colors.Black,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    private void DrainEvents()
    {
        if (_controller is null)
        {
            return;
        }

        int count = _controller.ReadEvents(_eventBuffer);
        for (int index = 0; index < count; index++)
        {
            CinematicEvent eventData = _eventBuffer[index];
            if (eventData.Kind == CinematicEventKind.Completed)
            {
                HandoffToGameplay();
                continue;
            }

            if (!string.IsNullOrEmpty(eventData.AnimationCue)
                && _animationPlayer is not null
                && GodotObject.IsInstanceValid(_animationPlayer))
            {
                _animationPlayer.Play(eventData.AnimationCue);
            }

            if (!string.IsNullOrEmpty(eventData.SubtitleLocalizationKey)
                && UiBridge is not null
                && GodotObject.IsInstanceValid(UiBridge))
            {
                UiBridge.ShowSubtitle(eventData.SubtitleLocalizationKey, eventData.SpeakerTag ?? string.Empty);
            }

            if (!string.IsNullOrEmpty(eventData.AudioCue) && Soundscape is not null && GodotObject.IsInstanceValid(Soundscape))
            {
                Soundscape.TriggerCue(eventData.AudioCue);
            }
        }
    }

    private void ApplyFrame(CinematicFrame frame)
    {
        if (_cinematicCamera is null || !GodotObject.IsInstanceValid(_cinematicCamera))
        {
            return;
        }

        Vector3 position = ToGodot(frame.CameraPosition);
        Vector3 target = ToGodot(frame.CameraTarget);
        _cinematicCamera.GlobalPosition = position;
        if ((target - _lastLookAt).LengthSquared() > 0.000001f)
        {
            _cinematicCamera.LookAt(target, Vector3.Up);
            _lastLookAt = target;
        }

        if (_cameraAttributes is not null)
        {
            _cameraAttributes.DofBlurAmount = Mathf.Clamp(frame.DepthOfField, 0.0f, 1.0f);
            _cameraAttributes.DofBlurFarEnabled = frame.DepthOfField > 0.001f;
        }

        if (_atmosphere?.Environment is { } environment)
        {
            environment.AmbientLightEnergy = Mathf.Lerp(0.40f, 0.65f, frame.Letterbox);
            environment.GlowIntensity = Mathf.Lerp(0.15f, 0.35f, frame.DepthOfField);
        }

        if (TorchLights is not null)
        {
            for (int index = 0; index < TorchLights.Length; index++)
            {
                Light3D? light = TorchLights[index];
                if (light is not null && GodotObject.IsInstanceValid(light))
                {
                    light.LightEnergy = Mathf.Lerp(0.65f, 1.0f, frame.DepthOfField);
                }
            }
        }

        UpdateLetterbox(frame.Letterbox);
    }

    private void UpdateLetterbox(float amount)
    {
        amount = Mathf.Clamp(amount, 0.0f, 1.0f);
        Vector2 viewportSize = _viewport?.GetVisibleRect().Size ?? _lastViewportSize;
        bool viewportChanged = viewportSize != _lastViewportSize;
        if (Mathf.IsEqualApprox(amount, _lastLetterbox) && !viewportChanged)
        {
            return;
        }

        _lastLetterbox = amount;
        _lastViewportSize = viewportSize;
        if (_topBar is null || _bottomBar is null || viewportSize.X <= 0.0f || viewportSize.Y <= 0.0f)
        {
            return;
        }

        float barHeight = Mathf.Max(0.0f, (viewportSize.Y - viewportSize.X / WidescreenAspect) * 0.5f) * amount;
        _topBar.Position = Vector2.Zero;
        _topBar.Size = new Vector2(viewportSize.X, barHeight);
        _bottomBar.Position = new Vector2(0.0f, viewportSize.Y - barHeight);
        _bottomBar.Size = new Vector2(viewportSize.X, barHeight);
    }

    private void SetLetterboxVisible(bool visible)
    {
        if (_letterboxLayer is not null && GodotObject.IsInstanceValid(_letterboxLayer))
        {
            _letterboxLayer.Visible = visible;
        }
    }

    private void OnViewportSizeChanged() =>
        UpdateLetterbox(_lastLetterbox < 0.0f ? 0.0f : _lastLetterbox);

    private static Vector3 ToGodot(System.Numerics.Vector3 value) => new(value.X, value.Y, value.Z);
}
