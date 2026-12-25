namespace BladesOfTheDeccan.Core.Save;

using System.Runtime.InteropServices;

/// <summary>Semantic version shell for versioned JSON save data.</summary>
/// <param name="Major">Breaking save-format version.</param>
/// <param name="Minor">Backward-compatible save-format version.</param>
/// <param name="Patch">Non-breaking save-format revision.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct SaveVersion(int Major, int Minor, int Patch)
{
    /// <summary>Gets the current save-format version.</summary>
    public static SaveVersion Current => new(1, 0, 0);

    /// <summary>Checks whether a save can be read by a target version.</summary>
    /// <param name="target">Target reader version.</param>
    /// <returns>True when the save major version matches and its minor/patch version is not newer.</returns>
    public bool IsCompatibleWith(SaveVersion target) =>
        Major == target.Major
        && (Minor < target.Minor || (Minor == target.Minor && Patch <= target.Patch));
}
