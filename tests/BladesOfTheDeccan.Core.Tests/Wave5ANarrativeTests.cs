namespace BladesOfTheDeccan.Core.Tests;

using System;
using BladesOfTheDeccan.Core.Cinematic;
using BladesOfTheDeccan.Core.Codex;
using BladesOfTheDeccan.Core.Narrative;
using Xunit;

public sealed class Wave5ANarrativeTests
{
    [Fact]
    public void CinematicSamplesInterpolatesAndSkipsExactlyOnce()
    {
        CinematicController controller = new(CinematicTimeline.CreateDefault());
        controller.Play();
        controller.Advance(2.0f);
        CinematicFrame frame = controller.CurrentFrame;
        Assert.True(frame.CameraPosition.X < 7.0f && frame.CameraPosition.X > 3.0f);
        Assert.True(frame.Letterbox > 0.0f && frame.Letterbox < 1.0f);

        controller.Pause();
        float paused = controller.CurrentTime;
        controller.Advance(1.0f);
        Assert.Equal(paused, controller.CurrentTime);
        controller.Resume();
        controller.Skip();
        controller.Skip();

        var events = new CinematicEvent[16];
        int count = controller.ReadEvents(events);
        int completions = 0;
        for (int index = 0; index < count; index++)
        {
            if (events[index].Kind == CinematicEventKind.Completed)
            {
                completions++;
            }
        }

        Assert.Equal(1, completions);
        Assert.True(controller.CurrentFrame.IsComplete);
    }

    [Fact]
    public void SubtitlesScheduleInOrderAndResolveDevanagari()
    {
        var controller = new SubtitleController(SubtitleController.CreateDefaultCues());
        controller.Advance(3.0f);
        var due = new SubtitleCue[4];
        int count = controller.DrainDue(due);
        Assert.Equal(2, count);
        Assert.Equal("cinematic.rajgad.arrival", due[0].LocalizationKey);
        Assert.Equal("Shivaji Maharaj", due[1].SpeakerTag);

        var localization = SubtitleLocalizationCatalog.CreateDefaults();
        Assert.Equal("घाटी सावध आहे.", localization.Resolve("cinematic.rajgad.arrival", SubtitleLanguage.MarathiDevanagari));
        Assert.Equal("हर हर महादेव!", localization.Resolve("cinematic.rajgad.camp", SubtitleLanguage.HindiDevanagari));
    }

    [Fact]
    public void BarksHonorPriorityPreemptionAndCooldown()
    {
        var controller = new MavlaBarkController(new[]
        {
            new DiegeticBark("ambient", "Mavla", "bark.rally", BarkPriority.Ambient, 0.0f, 1.0f),
            new DiegeticBark("urgent", "Mavla", "bark.archers", BarkPriority.Urgent, 0.0f, 1.0f),
            new DiegeticBark("critical", "Mavla", "bark.rally", BarkPriority.Critical, 5.0f, 1.0f),
        });
        Assert.Equal(BarkRequestResult.Played, controller.Request("ambient"));
        Assert.Equal(BarkRequestResult.Played, controller.Request("urgent"));
        Assert.Equal(BarkRequestResult.LowerPriority, controller.Request("ambient"));
        Assert.Equal(BarkRequestResult.Played, controller.Request("critical"));
        Assert.Equal(BarkRequestResult.CooldownActive, controller.Request("critical"));
        controller.Advance(6.0f);
        Assert.Null(controller.ActiveBark);
        Assert.Equal(BarkRequestResult.Played, controller.Request("ambient"));
    }

    [Fact]
    public void CodexTracksUnlockAndReadStates()
    {
        var tracker = new CodexTracker(CodexCatalog.CreateDefaults());
        Assert.True(tracker.IsUnlocked("rajgad_foothills"));
        Assert.False(tracker.IsUnlocked("mavla_squad"));
        Assert.True(tracker.Unlock("mavla_squad"));
        Assert.True(tracker.MarkRead("mavla_squad"));
        Assert.False(tracker.MarkRead("mavla_squad"));
        Assert.True(tracker.IsRead("mavla_squad"));
        Assert.False(tracker.MarkRead("sinhagad"));
    }
}
