namespace BladesOfTheDeccan.Core.Save;

using System;

/// <summary>Immutable envelope shell for a version and its JSON payload.</summary>
public sealed record SaveEnvelope
{
    /// <summary>Creates a save envelope.</summary>
    /// <param name="version">Save-format version.</param>
    /// <param name="payloadJson">JSON payload text.</param>
    public SaveEnvelope(SaveVersion version, string payloadJson)
    {
        Version = version;
        PayloadJson = payloadJson ?? throw new ArgumentNullException(nameof(payloadJson));
    }

    /// <summary>Gets the save-format version.</summary>
    public SaveVersion Version { get; }

    /// <summary>Gets the JSON payload text.</summary>
    public string PayloadJson { get; }
}
