namespace BladesOfTheDeccan.Core.Audio;

using System;
using System.Numerics;

/// <summary>Typed acoustic event bus with distance and monsoon-rain attenuation.</summary>
public sealed class AcousticBus
{
    /// <summary>Maximum distance at which an event has any audible loudness.</summary>
    public const float MaxAudibleRangeMeters = 80.0f;

    private readonly SpatialHashGrid _grid;
    private float _rainAmbientNoise;

    /// <summary>Creates an acoustic bus with preallocated spatial storage.</summary>
    /// <param name="cellSizeMeters">Positive spatial hash cell width.</param>
    /// <param name="capacity">Maximum occupied cells.</param>
    /// <param name="eventsPerCell">Recent events retained per cell.</param>
    /// <param name="rainAmbientNoise">Monsoon rain noise in the range zero through one.</param>
    public AcousticBus(
        int cellSizeMeters = 4,
        int capacity = 256,
        int eventsPerCell = 8,
        float rainAmbientNoise = 0.35f
    )
    {
        _grid = new SpatialHashGrid(cellSizeMeters, capacity, eventsPerCell);
        RainAmbientNoise = rainAmbientNoise;
    }

    /// <summary>Gets or sets monsoon rain ambient noise in the range zero through one.</summary>
    public float RainAmbientNoise
    {
        get => _rainAmbientNoise;
        set
        {
            if (!float.IsFinite(value) || value < 0.0f || value > 1.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _rainAmbientNoise = value;
        }
    }

    /// <summary>Publishes one typed event into the spatial grid.</summary>
    /// <param name="eventData">Event to publish.</param>
    public void Publish(AcousticEvent eventData) => _grid.Add(eventData);

    /// <summary>Clears all published events without allocating.</summary>
    public void Clear() => _grid.Clear();

    /// <summary>Queries and attenuates events into caller-owned storage.</summary>
    /// <param name="listenerPosition">Listener position in world metres.</param>
    /// <param name="radius">Maximum query radius in metres.</param>
    /// <param name="destination">Output span for attenuated events.</param>
    /// <returns>Number of audible events written to the span.</returns>
    public int Query(Vector3 listenerPosition, float radius, Span<AcousticEvent> destination)
    {
        int rawCount = _grid.Query(listenerPosition, radius, destination);
        int outputCount = 0;
        float rainFactor = MathF.Max(0.0f, 1.0f - (_rainAmbientNoise * 0.80f));
        for (int index = 0; index < rawCount; index++)
        {
            AcousticEvent eventData = destination[index];
            float distance = (eventData.Position - listenerPosition).Length();
            float distanceFactor = MathF.Max(0.0f, 1.0f - (distance / MaxAudibleRangeMeters));
            AcousticEvent attenuated = eventData.WithLoudness(eventData.Loudness * distanceFactor * rainFactor);
            if (attenuated.Loudness <= 0.0001f)
            {
                continue;
            }

            destination[outputCount] = attenuated;
            outputCount++;
        }

        return outputCount;
    }
}
