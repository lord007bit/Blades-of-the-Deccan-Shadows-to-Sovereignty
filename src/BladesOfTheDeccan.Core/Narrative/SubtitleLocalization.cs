namespace BladesOfTheDeccan.Core.Narrative;

using System;

/// <summary>Localized text for one stable subtitle key.</summary>
public sealed record SubtitleLocalization
{
    /// <summary>Creates a localized subtitle record.</summary>
    /// <param name="key">Stable localization key.</param>
    /// <param name="english">English text.</param>
    /// <param name="marathiDevanagari">Marathi Devanagari text.</param>
    /// <param name="hindiDevanagari">Hindi Devanagari text.</param>
    public SubtitleLocalization(string key, string english, string marathiDevanagari, string hindiDevanagari)
    {
        Key = string.IsNullOrWhiteSpace(key) ? throw new ArgumentException("A localization key is required.", nameof(key)) : key;
        English = english ?? throw new ArgumentNullException(nameof(english));
        MarathiDevanagari = marathiDevanagari ?? throw new ArgumentNullException(nameof(marathiDevanagari));
        HindiDevanagari = hindiDevanagari ?? throw new ArgumentNullException(nameof(hindiDevanagari));
    }

    /// <summary>Gets the stable localization key.</summary>
    public string Key { get; }

    /// <summary>Gets English text.</summary>
    public string English { get; }

    /// <summary>Gets Marathi Devanagari text.</summary>
    public string MarathiDevanagari { get; }

    /// <summary>Gets Hindi Devanagari text.</summary>
    public string HindiDevanagari { get; }

    /// <summary>Resolves text for a language.</summary>
    /// <param name="language">Requested language.</param>
    /// <returns>Localized text.</returns>
    public string GetText(SubtitleLanguage language) => language switch
    {
        SubtitleLanguage.English => English,
        SubtitleLanguage.MarathiDevanagari => MarathiDevanagari,
        SubtitleLanguage.HindiDevanagari => HindiDevanagari,
        _ => throw new ArgumentOutOfRangeException(nameof(language)),
    };
}
