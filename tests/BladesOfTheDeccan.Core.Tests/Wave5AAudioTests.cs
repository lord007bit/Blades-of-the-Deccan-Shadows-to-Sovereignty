namespace BladesOfTheDeccan.Core.Tests;

using System;
using BladesOfTheDeccan.Core.Audio;
using Xunit;

public sealed class Wave5AAudioTests
{
    [Fact]
    public void SoundscapeTransitionsAndIntensityAreDeterministic()
    {
        var soundscape = new SoundscapeStateMachine();
        Assert.Equal(SoundscapeState.CampAmbience, soundscape.State);
        soundscape.TransitionTo(SoundscapeState.StealthTension);
        soundscape.Tick(0.1f);
        Assert.Equal(SoundscapeState.StealthTension, soundscape.State);
        Assert.True(soundscape.Intensity > 0.25f && soundscape.Intensity < 0.45f);
        soundscape.Tick(1.0f);
        Assert.Equal(0.45f, soundscape.Intensity, 3);
        soundscape.TransitionTo(SoundscapeState.Skirmish);
        soundscape.TransitionTo(SoundscapeState.SiegeRally);
        soundscape.Tick(2.0f);
        Assert.Equal(1.0f, soundscape.Intensity, 3);
        Assert.Equal(3UL, soundscape.Revision);
        soundscape.TransitionTo(SoundscapeState.VictoryDebrief);
        Assert.Equal(SoundscapeState.VictoryDebrief, soundscape.State);
    }

    [Fact]
    public void InstrumentCuesHonorIndependentCooldowns()
    {
        var soundscape = new SoundscapeStateMachine();
        Assert.NotNull(soundscape.TriggerCue(SoundscapeInstrument.Tutari));
        Assert.Null(soundscape.TriggerCue(SoundscapeInstrument.Tutari));
        Assert.NotNull(soundscape.TriggerCue(SoundscapeInstrument.Nagada));
        Assert.NotNull(soundscape.TriggerCue(SoundscapeInstrument.Shankha));
        soundscape.Tick(2.0f);
        Assert.NotNull(soundscape.TriggerCue(SoundscapeInstrument.Tutari));
        Assert.Null(soundscape.TriggerCue((SoundscapeInstrument)99));
    }
}
