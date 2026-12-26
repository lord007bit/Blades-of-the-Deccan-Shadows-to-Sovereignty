namespace BladesOfTheDeccan.Core.Narrative;

using System;
using System.Collections.Generic;

/// <summary>English, Marathi Devanagari, and Hindi Devanagari subtitle catalog.</summary>
public sealed class SubtitleLocalizationCatalog
{
    private readonly Dictionary<string, SubtitleLocalization> _entries;

    /// <summary>Creates a localization catalog.</summary>
    /// <param name="entries">Localized entries.</param>
    public SubtitleLocalizationCatalog(IEnumerable<SubtitleLocalization> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _entries = new Dictionary<string, SubtitleLocalization>(StringComparer.Ordinal);
        foreach (SubtitleLocalization entry in entries)
        {
            if (entry is null)
            {
                throw new ArgumentException("A localization entry cannot be null.", nameof(entries));
            }

            _entries[entry.Key] = entry;
        }
    }

    /// <summary>Resolves a key, falling back to the key when no translation exists.</summary>
    /// <param name="key">Stable localization key.</param>
    /// <param name="language">Requested language.</param>
    /// <returns>Localized text or the original key.</returns>
    public string Resolve(string key, SubtitleLanguage language)
    {
        if (key is not null && _entries.TryGetValue(key, out SubtitleLocalization? entry))
        {
            return entry.GetText(language);
        }

        return key ?? string.Empty;
    }

    /// <summary>Creates the initial Rajgad cinematic localization set.</summary>
    /// <returns>A catalog with all three language columns populated.</returns>
    public static SubtitleLocalizationCatalog CreateDefaults() => new(
        new[]
        {
            new SubtitleLocalization("cinematic.rajgad.arrival", "The foothills are watchful.", "घाटी सावध आहे.", "पर्वत की तलहटी सतर्क है।"),
            new SubtitleLocalization("cinematic.rajgad.council", "The war camp is ready.", "युद्ध छावणी सज्ज आहे.", "युद्ध शिविर तैयार है।"),
            new SubtitleLocalization("cinematic.rajgad.camp", "Har Har Mahadev!", "हर हर महादेव!", "हर हर महादेव!"),
            new SubtitleLocalization("bark.archers", "Archers on the ridge!", "टेकडीवर बाणधारक!", "पहाड़ी पर धनुर्धारी!"),
            new SubtitleLocalization("bark.mashal", "Mashal extinguished!", "मशाल विझली!", "मशाल बुझ गई!"),
            new SubtitleLocalization("bark.rally", "Rally the Mavla!", "मावळांना एकत्र करा!", "मराठा सैनिकों को एकत्र करें!"),
        }
    );
}
