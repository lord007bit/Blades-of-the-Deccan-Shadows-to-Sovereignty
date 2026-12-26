namespace BladesOfTheDeccan.Core.Tests;

using System;
using System.Numerics;
using BladesOfTheDeccan.Core.Audio;
using Xunit;

public sealed class AcousticsTests
{
    [Fact]
    public void TypedEventsRetainKindAndArmorWeight()
    {
        Assert.Equal(AcousticEventKind.Footstep, AcousticEvent.Footstep(1, Vector3.Zero).Kind);
        Assert.Equal(AcousticEventKind.SwordClash, AcousticEvent.SwordClash(1, Vector3.Zero).Kind);
        Assert.Equal(AcousticEventKind.ToradarGunshot, AcousticEvent.ToradarGunshot(1, Vector3.Zero).Kind);
        Assert.Equal(AcousticEventKind.TutariHorn, AcousticEvent.TutariHorn(1, Vector3.Zero).Kind);
        Assert.Equal(AcousticEventKind.TorchExtinguished, AcousticEvent.TorchExtinguished(1, Vector3.Zero).Kind);

        AcousticEvent heavy = AcousticEvent.Armor(2, Vector3.Zero, ArmorWeightClass.Heavy);
        AcousticEvent light = AcousticEvent.Armor(2, Vector3.Zero, ArmorWeightClass.Light);
        Assert.Equal(AcousticEventKind.Armor, heavy.Kind);
        Assert.Equal(ArmorWeightClass.Heavy, heavy.ArmorWeightClass);
        Assert.True(heavy.Loudness > light.Loudness);
    }

    [Fact]
    public void AcousticBusAttenuatesDistanceAndRain()
    {
        var bus = new AcousticBus(rainAmbientNoise: 0.0f);
        bus.Publish(AcousticEvent.Footstep(1, new Vector3(4.0f, 0.0f, 0.0f), 0.8f));
        var output = new AcousticEvent[4];
        int count = bus.Query(Vector3.Zero, 10.0f, output);

        Assert.Equal(1, count);
        float dryLoudness = output[0].Loudness;
        Assert.Equal(0.8f * 0.95f, dryLoudness, 4);

        bus.RainAmbientNoise = 0.8f;
        count = bus.Query(Vector3.Zero, 10.0f, output);
        Assert.Equal(1, count);
        Assert.True(output[0].Loudness < dryLoudness);
        Assert.Equal(dryLoudness * 0.36f, output[0].Loudness, 4);
    }

    [Fact]
    public void SpatialGridRetainsRecentEventsAndClears()
    {
        var grid = new SpatialHashGrid(cellSizeMeters: 2, capacity: 8, eventsPerCell: 2);
        grid.Add(AcousticEvent.Footstep(1, Vector3.Zero));
        grid.Add(AcousticEvent.SwordClash(2, Vector3.Zero));
        grid.Add(AcousticEvent.TutariHorn(3, Vector3.Zero));
        var output = new AcousticEvent[4];

        Assert.Equal(2, grid.Query(Vector3.Zero, 1.0f, output));
        Assert.Contains(output, item => item.Kind == AcousticEventKind.SwordClash);
        Assert.Contains(output, item => item.Kind == AcousticEventKind.TutariHorn);
        Assert.Throws<ArgumentException>(() => grid.Query(Vector3.Zero, 1.0f, new AcousticEvent[1]));

        grid.Clear();
        Assert.Equal(0, grid.Query(Vector3.Zero, 10.0f, output));
    }

    [Fact]
    public void AcousticBusAcceptsTorchExtinguishedEvents()
    {
        var bus = new AcousticBus(rainAmbientNoise: 0.0f);
        bus.Publish(AcousticEvent.TorchExtinguished(1000, Vector3.Zero));
        var output = new AcousticEvent[1];

        Assert.Equal(1, bus.Query(Vector3.Zero, 10.0f, output));
        Assert.Equal(AcousticEventKind.TorchExtinguished, output[0].Kind);
    }

    [Fact]
    public void AcousticQueryHotPathDoesNotAllocate()
    {
        var bus = new AcousticBus();
        bus.Publish(AcousticEvent.Footstep(1, new Vector3(1.0f, 0.0f, 0.0f)));
        bus.Publish(AcousticEvent.ToradarGunshot(2, new Vector3(2.0f, 0.0f, 0.0f)));
        var output = new AcousticEvent[8];
        _ = bus.Query(Vector3.Zero, 10.0f, output);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int iteration = 0; iteration < 128; iteration++)
        {
            _ = bus.Query(Vector3.Zero, 10.0f, output);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
