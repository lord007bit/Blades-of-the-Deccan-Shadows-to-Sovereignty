namespace BladesOfTheDeccan.Core.Stealth;

/// <summary>Three-stage guard perception state.</summary>
public enum GuardPerceptionState
{
    /// <summary>No target has been accumulated.</summary>
    Unaware,
    /// <summary>A target is being investigated.</summary>
    Suspicious,
    /// <summary>The guard has raised a local alarm.</summary>
    Alerted,
}
