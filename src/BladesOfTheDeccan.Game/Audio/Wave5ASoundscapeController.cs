namespace BladesOfTheDeccan.Game.Audio;

using System;
using BladesOfTheDeccan.Core.Audio;
using Godot;

/// <summary>Godot 4.8 AudioStreamInteractive adaptive soundscape bridge.</summary>
public partial class Wave5ASoundscapeController : Node
{
    private const int ClipCount = 5;
    private static readonly string[] ClipPaths =
    {
        "res://assets/audio/wave5a_camp_ambience.ogg",
        "res://assets/audio/wave5a_stealth_tension.ogg",
        "res://assets/audio/wave5a_skirmish.ogg",
        "res://assets/audio/wave5a_siege_rally.ogg",
        "res://assets/audio/wave5a_victory_debrief.ogg",
    };

    private static readonly string[] InstrumentPaths =
    {
        "res://assets/audio/placeholders/tutari.ogg",
        "res://assets/audio/placeholders/nagada.ogg",
        "res://assets/audio/placeholders/shankha.ogg",
    };

    private static readonly string[] Tier3InstrumentPaths =
    {
        "res://assets/audio/tier3/tutari.ogg",
        "res://assets/audio/tier3/nagada.ogg",
        "res://assets/audio/tier3/shankha.ogg",
    };

    private readonly SoundscapeStateMachine _soundscape = new();
    private readonly AudioStream[] _clipStreams = new AudioStream[ClipCount];
    private readonly AudioStream[] _instrumentStreams = new AudioStream[3];
    private AudioStreamPlayer[] _musicAndCuePlayers = Array.Empty<AudioStreamPlayer>();
    private AudioStreamPlayer3D[] _spatialPlayers = Array.Empty<AudioStreamPlayer3D>();
    private AudioStreamPlayer? _musicPlayer;
    private AudioStreamPlayer3D? _spatialSfx;
    private AudioStreamPlayer? _nonSpatialSfx;
    private AudioStream? _interactiveStream;
    private AudioStreamPlayback? _interactivePlayback;
    private float _lastIntensity = -1.0f;
    private int _lastClip = -1;

    /// <summary>Gets the Core soundscape state machine.</summary>
    public SoundscapeStateMachine Soundscape => _soundscape;

    /// <summary>Gets the interactive stream when the Godot module is available.</summary>
    public AudioStream? InteractiveStream => _interactiveStream;

    /// <summary>Gets whether playback finished since the last state change.</summary>
    public bool PlaybackFinished { get; private set; }

    /// <summary>Gets the exact Tier 3 Tutari drop-in path.</summary>
    public static string Tier3TutariPath => Tier3InstrumentPaths[0];

    /// <summary>Gets the exact Tier 3 Nagada drop-in path.</summary>
    public static string Tier3NagadaPath => Tier3InstrumentPaths[1];

    /// <summary>Gets the exact Tier 3 Shankha drop-in path.</summary>
    public static string Tier3ShankhaPath => Tier3InstrumentPaths[2];

    public override void _Ready()
    {
        BuildPlayers();
        LoadStreams();
        ConfigureInteractiveStream();
        _musicPlayer!.Stream = _interactiveStream ?? _clipStreams[0];
        _musicPlayer.Play();
        CapturePlayback();
        ApplyState(true);
    }

    /// <summary>Transitions the Core state and interactive music clip.</summary>
    /// <param name="state">Requested soundscape state.</param>
    public void SetState(SoundscapeState state)
    {
        _soundscape.TransitionTo(state);
        PlaybackFinished = false;
        ApplyState(false);
    }

    /// <summary>Sets a custom intensity target.</summary>
    /// <param name="intensity">Target intensity from zero through one.</param>
    public void SetIntensity(float intensity)
    {
        _soundscape.SetIntensity(intensity);
        ApplyIntensity();
    }

    /// <summary>Triggers a named Tutari, Nagada, or Shankha cue.</summary>
    /// <param name="cueId">Case-insensitive instrument name.</param>
    /// <returns>True when the Core cue and audio player were triggered.</returns>
    public bool TriggerCue(string cueId)
    {
        SoundscapeInstrument? instrument = ParseInstrument(cueId);
        if (instrument is null)
        {
            return false;
        }

        SoundscapeCue? cue = _soundscape.TriggerCue(instrument.Value);
        if (cue is null)
        {
            return false;
        }

        int index = (int)instrument.Value;
        AudioStreamPlayer? player = _musicAndCuePlayers.Length > index + 1
            ? _musicAndCuePlayers[index + 1]
            : null;
        if (player is not null && GodotObject.IsInstanceValid(player))
        {
            player.Stream = _instrumentStreams[index];
            player.Play();
        }

        return true;
    }

    /// <summary>Plays a spatial SFX stream at a world position.</summary>
    /// <param name="resourcePath">Godot resource path.</param>
    /// <param name="worldPosition">Spatial anchor.</param>
    public void PlaySpatialSfx(string resourcePath, Vector3 worldPosition)
    {
        if (_spatialSfx is null || !GodotObject.IsInstanceValid(_spatialSfx))
        {
            return;
        }

        AudioStream? stream = LoadAudio(resourcePath) ?? CreateProceduralStream(0);
        _spatialSfx.Stream = stream;
        _spatialSfx.Position = worldPosition;
        _spatialSfx.Play();
    }

    /// <summary>Plays a non-spatial SFX stream.</summary>
    /// <param name="resourcePath">Godot resource path.</param>
    public void PlayNonSpatialSfx(string resourcePath)
    {
        if (_nonSpatialSfx is null || !GodotObject.IsInstanceValid(_nonSpatialSfx))
        {
            return;
        }

        _nonSpatialSfx.Stream = LoadAudio(resourcePath) ?? CreateProceduralStream(1);
        _nonSpatialSfx.Play();
    }

    public override void _Process(double delta)
    {
        _soundscape.Tick((float)delta);
        CapturePlayback();
        ApplyState(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        // Audio presentation is advanced in _Process; physics performs no work or allocation.
        _ = delta;
    }

    public override void _ExitTree()
    {
        for (int index = 0; index < _musicAndCuePlayers.Length; index++)
        {
            AudioStreamPlayer? player = _musicAndCuePlayers[index];
            if (player is not null && GodotObject.IsInstanceValid(player))
            {
                player.Finished -= OnPlaybackFinished;
            }
        }

        for (int index = 0; index < _spatialPlayers.Length; index++)
        {
            AudioStreamPlayer3D? player = _spatialPlayers[index];
            if (player is not null && GodotObject.IsInstanceValid(player))
            {
                player.Finished -= OnPlaybackFinished;
            }
        }

        _interactivePlayback = null;
        _interactiveStream = null;
        base._ExitTree();
    }

    private void BuildPlayers()
    {
        var musicPlayer = new AudioStreamPlayer { Name = "AdaptiveMusic", MaxPolyphony = 1 };
        _musicPlayer = musicPlayer;
        AddChild(musicPlayer);
        var cuePlayers = new AudioStreamPlayer[3];
        string[] names = { "TutariCue", "NagadaCue", "ShankhaCue" };
        for (int index = 0; index < cuePlayers.Length; index++)
        {
            cuePlayers[index] = new AudioStreamPlayer { Name = names[index], MaxPolyphony = 2 };
            AddChild(cuePlayers[index]);
        }

        var spatialSfx = new AudioStreamPlayer3D { Name = "SpatialSfx", MaxDistance = 35.0f, UnitSize = 4.0f };
        _spatialSfx = spatialSfx;
        AddChild(spatialSfx);
        var nonSpatialSfx = new AudioStreamPlayer { Name = "NonSpatialSfx", MaxPolyphony = 2 };
        _nonSpatialSfx = nonSpatialSfx;
        AddChild(nonSpatialSfx);
        _musicAndCuePlayers = new AudioStreamPlayer[5];
        _musicAndCuePlayers[0] = musicPlayer;
        cuePlayers.CopyTo(_musicAndCuePlayers, 1);
        _musicAndCuePlayers[4] = nonSpatialSfx;
        _spatialPlayers = new AudioStreamPlayer3D[] { spatialSfx };
        for (int index = 0; index < _musicAndCuePlayers.Length; index++)
        {
            _musicAndCuePlayers[index].Finished += OnPlaybackFinished;
        }

        for (int index = 0; index < _spatialPlayers.Length; index++)
        {
            _spatialPlayers[index].Finished += OnPlaybackFinished;
        }
    }

    private void LoadStreams()
    {
        for (int index = 0; index < ClipPaths.Length; index++)
        {
            _clipStreams[index] = LoadAudio(ClipPaths[index]) ?? CreateProceduralStream(index);
        }

        for (int index = 0; index < InstrumentPaths.Length; index++)
        {
            _instrumentStreams[index] = LoadAudio(Tier3InstrumentPaths[index])
                ?? LoadAudio(InstrumentPaths[index])
                ?? CreateProceduralStream(index + 2);
        }
    }

    private void ConfigureInteractiveStream()
    {
        if (!ClassDB.ClassExists("AudioStreamInteractive"))
        {
            return;
        }

        GodotObject? interactive = ClassDB.Instantiate("AudioStreamInteractive").AsGodotObject();
        _interactiveStream = interactive as AudioStream;
        if (_interactiveStream is null)
        {
            return;
        }

        _interactiveStream.Set("clip_count", ClipCount);
        _interactiveStream.Set("initial_clip", 0);
        for (int index = 0; index < ClipCount; index++)
        {
            _interactiveStream.Call("set_clip_name", index, ((SoundscapeState)index).ToString());
            _interactiveStream.Call("set_clip_stream", index, _clipStreams[index]);
        }

        for (int from = 0; from < ClipCount; from++)
        {
            for (int to = 0; to < ClipCount; to++)
            {
                if (from != to)
                {
                    _interactiveStream.Call("add_transition", from, to, 0, 1, 4, 0.5f, false, -1, false);
                }
            }
        }
    }

    private void CapturePlayback()
    {
        if (_interactivePlayback is not null || _musicPlayer is null || !GodotObject.IsInstanceValid(_musicPlayer))
        {
            return;
        }

        _interactivePlayback = _musicPlayer.GetStreamPlayback();
    }

    private void ApplyState(bool force)
    {
        int clip = (int)_soundscape.State;
        if (!force && clip == _lastClip)
        {
            ApplyIntensity();
            return;
        }

        _lastClip = clip;
        if (_interactivePlayback is not null && GodotObject.IsInstanceValid(_interactivePlayback))
        {
            _interactivePlayback.Call("switch_to_clip", clip);
        }

        ApplyIntensity();
    }

    private void ApplyIntensity()
    {
        float intensity = _soundscape.Intensity;
        if (Mathf.IsEqualApprox(intensity, _lastIntensity) || _musicPlayer is null || !GodotObject.IsInstanceValid(_musicPlayer))
        {
            return;
        }

        _lastIntensity = intensity;
        _musicPlayer.VolumeDb = intensity <= 0.001f ? -80.0f : Mathf.LinearToDb(intensity);
    }

    private static SoundscapeInstrument? ParseInstrument(string cueId)
    {
        if (string.Equals(cueId, "tutari", StringComparison.OrdinalIgnoreCase))
        {
            return SoundscapeInstrument.Tutari;
        }

        if (string.Equals(cueId, "nagada", StringComparison.OrdinalIgnoreCase))
        {
            return SoundscapeInstrument.Nagada;
        }

        if (string.Equals(cueId, "shankha", StringComparison.OrdinalIgnoreCase))
        {
            return SoundscapeInstrument.Shankha;
        }

        return null;
    }

    private static AudioStream? LoadAudio(string path) =>
        ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;

    private static AudioStreamWav CreateProceduralStream(int variant)
    {
        const int sampleRate = 22050;
        const int sampleCount = 2048;
        var bytes = new byte[sampleCount * 2];
        for (int index = 0; index < sampleCount; index++)
        {
            float phase = index * (0.025f + variant * 0.003f);
            short sample = (short)(MathF.Sin(phase) * (500.0f + variant * 100.0f));
            bytes[index * 2] = (byte)(sample & 0xff);
            bytes[index * 2 + 1] = (byte)((sample >> 8) & 0xff);
        }

        return new AudioStreamWav
        {
            Data = bytes,
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = sampleRate,
            Stereo = false,
            LoopMode = AudioStreamWav.LoopModeEnum.Forward,
            LoopBegin = 0,
            LoopEnd = sampleCount,
        };
    }

    private void OnPlaybackFinished() => PlaybackFinished = true;
}
