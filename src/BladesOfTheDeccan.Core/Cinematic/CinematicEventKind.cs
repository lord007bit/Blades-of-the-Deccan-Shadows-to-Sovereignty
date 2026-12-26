namespace BladesOfTheDeccan.Core.Cinematic;

/// <summary>Cinematic event categories consumed by Godot bridges.</summary>
public enum CinematicEventKind
{
    /// <summary>A timeline beat became due.</summary>
    Beat = 0,

    /// <summary>The timeline completed or was skipped.</summary>
    Completed = 1,
}
