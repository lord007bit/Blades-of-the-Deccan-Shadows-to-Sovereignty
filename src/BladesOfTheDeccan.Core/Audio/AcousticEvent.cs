namespace BladesOfTheDeccan.Core.Audio;

using System;
using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Immutable acoustic event value with a source position and loudness.</summary>
/// <param name="Kind">Event category.</param>
/// <param name="SourceId">Stable source identifier.</param>
/// <param name="Position">Source position in world metres.</param>
/// <param name="Loudness">Base or currently attenuated loudness.</param>
/// <param name="ArmorWeightClass">Armor modifier associated with the event.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct AcousticEvent(
    AcousticEventKind Kind,
    int SourceId,
    Vector3 Position,
    float Loudness,
    ArmorWeightClass ArmorWeightClass
)
{
    /// <summary>Creates a footstep event.</summary>
    /// <param name="sourceId">Stable source identifier.</param>
    /// <param name="position">Source position in world metres.</param>
    /// <param name="loudness">Base loudness.</param>
    public static AcousticEvent Footstep(int sourceId, Vector3 position, float loudness = 0.25f) =>
        new(AcousticEventKind.Footstep, sourceId, position, loudness, ArmorWeightClass.None);

    /// <summary>Creates an armor movement event scaled by weight class.</summary>
    /// <param name="sourceId">Stable source identifier.</param>
    /// <param name="position">Source position in world metres.</param>
    /// <param name="weightClass">Armor weight class.</param>
    /// <param name="loudness">Base loudness before the armor multiplier.</param>
    public static AcousticEvent Armor(
        int sourceId,
        Vector3 position,
        ArmorWeightClass weightClass,
        float loudness = 0.35f
    )
    {
        float multiplier = weightClass switch
        {
            ArmorWeightClass.Light => 0.8f,
            ArmorWeightClass.Medium => 1.0f,
            ArmorWeightClass.Heavy => 1.35f,
            _ => throw new ArgumentOutOfRangeException(nameof(weightClass)),
        };
        return new(
            AcousticEventKind.Armor,
            sourceId,
            position,
            loudness * multiplier,
            weightClass
        );
    }

    /// <summary>Creates a sword clash event.</summary>
    /// <param name="sourceId">Stable source identifier.</param>
    /// <param name="position">Source position in world metres.</param>
    /// <param name="loudness">Base loudness.</param>
    public static AcousticEvent SwordClash(int sourceId, Vector3 position, float loudness = 0.80f) =>
        new(AcousticEventKind.SwordClash, sourceId, position, loudness, ArmorWeightClass.None);

    /// <summary>Creates a Toradar gunshot event.</summary>
    /// <param name="sourceId">Stable source identifier.</param>
    /// <param name="position">Source position in world metres.</param>
    /// <param name="loudness">Base loudness.</param>
    public static AcousticEvent ToradarGunshot(int sourceId, Vector3 position, float loudness = 1.0f) =>
        new(AcousticEventKind.ToradarGunshot, sourceId, position, loudness, ArmorWeightClass.None);

    /// <summary>Creates a Tutari horn call event.</summary>
    /// <param name="sourceId">Stable source identifier.</param>
    /// <param name="position">Source position in world metres.</param>
    /// <param name="loudness">Base loudness.</param>
    public static AcousticEvent TutariHorn(int sourceId, Vector3 position, float loudness = 0.90f) =>
        new(AcousticEventKind.TutariHorn, sourceId, position, loudness, ArmorWeightClass.None);

    /// <summary>Creates an extinguished-torch investigation event.</summary>
    /// <param name="sourceId">Stable torch identifier.</param>
    /// <param name="position">Torch position in world metres.</param>
    /// <param name="loudness">Base loudness before distance and rain attenuation.</param>
    public static AcousticEvent TorchExtinguished(int sourceId, Vector3 position, float loudness = 0.55f) =>
        new(AcousticEventKind.TorchExtinguished, sourceId, position, loudness, ArmorWeightClass.None);

    /// <summary>Returns a copy with a newly attenuated loudness value.</summary>
    /// <param name="loudness">Non-negative finite loudness.</param>
    public AcousticEvent WithLoudness(float loudness)
    {
        if (!float.IsFinite(loudness) || loudness < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(loudness));
        }

        return new AcousticEvent(Kind, SourceId, Position, loudness, ArmorWeightClass);
    }
}
