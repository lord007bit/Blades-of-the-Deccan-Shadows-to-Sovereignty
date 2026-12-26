namespace BladesOfTheDeccan.Core.Save;

using System;

/// <summary>Serializable input, subtitle, and audio settings.</summary>
public sealed record PlayerSettings
{
    /// <summary>Gets or initializes the preferred input device.</summary>
    public string InputDevice { get; set; } = "keyboard_mouse";

    /// <summary>Gets or initializes mouse sensitivity.</summary>
    public float InputSensitivity { get; set; } = 1.0f;

    /// <summary>Gets or initializes vertical look inversion.</summary>
    public bool InvertYAxis { get; set; }

    /// <summary>Gets or initializes subtitle visibility.</summary>
    public bool SubtitlesEnabled { get; set; } = true;

    /// <summary>Gets or initializes the subtitle language code.</summary>
    public string SubtitleLanguage { get; set; } = "en";

    /// <summary>Gets or initializes subtitle scale.</summary>
    public float SubtitleScale { get; set; } = 1.0f;

    /// <summary>Gets or initializes master volume in the range zero through one.</summary>
    public float MasterVolume { get; set; } = 1.0f;

    /// <summary>Restores safe defaults and clamps numeric settings.</summary>
    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(InputDevice))
        {
            InputDevice = "keyboard_mouse";
        }

        if (string.IsNullOrWhiteSpace(SubtitleLanguage))
        {
            SubtitleLanguage = "en";
        }

        InputSensitivity = ClampFinite(InputSensitivity, 0.1f, 3.0f, 1.0f);
        SubtitleScale = ClampFinite(SubtitleScale, 0.5f, 2.0f, 1.0f);
        MasterVolume = ClampFinite(MasterVolume, 0.0f, 1.0f, 1.0f);
    }

    private static float ClampFinite(float value, float minimum, float maximum, float fallback) =>
        float.IsFinite(value) ? Math.Clamp(value, minimum, maximum) : fallback;
}
