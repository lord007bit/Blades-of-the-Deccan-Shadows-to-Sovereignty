namespace BladesOfTheDeccan.Core.Tests;

using System;
using System.Collections.Generic;
using BladesOfTheDeccan.Core.Contracts;
using BladesOfTheDeccan.Core.Events;
using BladesOfTheDeccan.Core.Mounting;
using BladesOfTheDeccan.Core.Save;
using Xunit;

public sealed class CoreContractTests
{
    [Fact]
    public void EventBusPublishesAndUnsubscribes()
    {
        var bus = new CoreEventBus();
        var received = new List<CoreEvent>();
        Action<CoreEvent> handler = received.Add;
        bus.Subscribe(handler);

        bus.Publish(new CoreEvent("test", 7, 2.0f));
        bus.Unsubscribe(handler);
        bus.Publish(new CoreEvent("test", 7, 3.0f));

        CoreEvent item = Assert.Single(received);
        Assert.Equal(7, item.SourceId);
        Assert.Equal(2.0f, item.Magnitude);
    }

    [Fact]
    public void SaveEnvelopeRetainsVersionAndPayload()
    {
        SaveVersion current = SaveVersion.Current;
        var envelope = new SaveEnvelope(current, "{}");

        Assert.Equal(1, current.Major);
        Assert.Equal(current, envelope.Version);
        Assert.Equal("{}", envelope.PayloadJson);
        Assert.True(current.IsCompatibleWith(new SaveVersion(1, 1, 0)));
        Assert.False(current.IsCompatibleWith(new SaveVersion(2, 0, 0)));
        Assert.Throws<ArgumentNullException>(() => new SaveEnvelope(current, null!));
    }

    [Fact]
    public void CampaignAndWeaponContractsRemainImmutableValues()
    {
        var weapon = new WeaponContract("talwar", 24.0f, 0.85f, 0.2f, 0.1f, 0.3f, 8.0f);
        var mission = new MissionManifestContract("ch02", 2, "Era1", "Javali", false, true);

        Assert.Equal("talwar", weapon.Id);
        Assert.Equal(0.85f, weapon.ReachMeters);
        Assert.Equal(2, mission.ChapterNumber);
        Assert.True(mission.IsExpansionSlot);
        Assert.False(mission.IsLaunchChapter);
    }

    [Fact]
    public void MountSeamHasNoEngineDependency()
    {
        var mount = new TestMount();
        mount.SetMounted(true);

        Assert.True(mount.IsMounted);
        Assert.Equal(1.25f, mount.GetLocomotionMultiplier());
    }

    private sealed class TestMount : IMountController
    {
        public bool IsMounted { get; private set; }

        public void SetMounted(bool mounted) => IsMounted = mounted;

        public float GetLocomotionMultiplier() => IsMounted ? 1.25f : 1.0f;
    }
}
