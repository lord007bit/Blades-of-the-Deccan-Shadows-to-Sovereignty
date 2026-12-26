namespace BladesOfTheDeccan.Core.Campaign;

using System;

/// <summary>Data-driven ten-chapter, three-era campaign metadata catalog.</summary>
public sealed class CampaignCatalog
{
    private static readonly string[] RajgadEntryRoutes = { "zunjar_machi", "bini_darwaja" };

    private readonly ChapterDefinition[] _chapters;
    private readonly EraDefinition[] _eras;

    /// <summary>Creates a catalog from caller-owned metadata.</summary>
    /// <param name="chapters">Chapter metadata slots.</param>
    /// <param name="eras">Era metadata slots.</param>
    public CampaignCatalog(ChapterDefinition[] chapters, EraDefinition[] eras)
    {
        ArgumentNullException.ThrowIfNull(chapters);
        ArgumentNullException.ThrowIfNull(eras);
        if (chapters.Length == 0 || eras.Length == 0)
        {
            throw new ArgumentException("A campaign needs chapters and eras.", nameof(chapters));
        }

        _chapters = (ChapterDefinition[])chapters.Clone();
        _eras = (EraDefinition[])eras.Clone();
        Array.Sort(_chapters, static (left, right) => left.ChapterNumber.CompareTo(right.ChapterNumber));
        Array.Sort(_eras, static (left, right) => string.CompareOrdinal(left.Id, right.Id));
    }

    /// <summary>Gets chapter slots in chapter-number order.</summary>
    public ReadOnlySpan<ChapterDefinition> Chapters => _chapters;

    /// <summary>Gets era slots in stable identifier order.</summary>
    public ReadOnlySpan<EraDefinition> Eras => _eras;

    /// <summary>Finds a chapter by stable identifier.</summary>
    /// <param name="chapterId">Stable chapter identifier.</param>
    /// <returns>The chapter, or null when the identifier is unknown.</returns>
    public ChapterDefinition? FindChapter(string chapterId)
    {
        if (chapterId is null)
        {
            return null;
        }

        foreach (ChapterDefinition chapter in _chapters)
        {
            if (string.Equals(chapter.Id, chapterId, StringComparison.Ordinal))
            {
                return chapter;
            }
        }

        return null;
    }

    /// <summary>Finds an era by stable identifier.</summary>
    /// <param name="eraId">Stable era identifier.</param>
    /// <returns>The era, or null when the identifier is unknown.</returns>
    public EraDefinition? FindEra(string eraId)
    {
        if (eraId is null)
        {
            return null;
        }

        foreach (EraDefinition era in _eras)
        {
            if (string.Equals(era.Id, eraId, StringComparison.Ordinal))
            {
                return era;
            }
        }

        return null;
    }

    /// <summary>Creates the Wave 5A metadata slots for the ten-chapter architecture.</summary>
    /// <returns>A catalog with Chapter 1 playable and later chapters reserved.</returns>
    public static CampaignCatalog CreateDefaults()
    {
        EraDefinition[] eras =
        {
            new("era1_foundations", "Era 1 · Foundations", 1, 4),
            new("era2_swarajya", "Era 2 · Swarajya", 5, 8),
            new("era3_sovereignty", "Era 3 · Sovereignty", 9, 10),
        };
        ChapterDefinition[] chapters =
        {
            new("ch01_torna_rajgad", 1, "era1_foundations", "Torna & Rajgad", RajgadEntryRoutes, true, false),
            new("ch02_javali", 2, "era1_foundations", "Javali", Array.Empty<string>()),
            new("ch03_pratapgad", 3, "era1_foundations", "Pratapgad", Array.Empty<string>()),
            new("ch04_panhala", 4, "era1_foundations", "Panhala", Array.Empty<string>()),
            new("ch05_lal_mahal", 5, "era2_swarajya", "Lal Mahal", Array.Empty<string>()),
            new("ch06_surat", 6, "era2_swarajya", "Surat", Array.Empty<string>()),
            new("ch07_sinhagad", 7, "era2_swarajya", "Sinhagad", Array.Empty<string>()),
            new("ch08_salher", 8, "era2_swarajya", "Salher", Array.Empty<string>()),
            new("ch09_raigad", 9, "era3_sovereignty", "Raigad", Array.Empty<string>()),
            new("ch10_vellore", 10, "era3_sovereignty", "Vellore", Array.Empty<string>()),
        };
        return new CampaignCatalog(chapters, eras);
    }
}
