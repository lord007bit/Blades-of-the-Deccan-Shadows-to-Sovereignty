namespace BladesOfTheDeccan.Core.Mounting;

/// <summary>Engine-independent seam for future mounted combat and cavalry expansions.</summary>
public interface IMountController
{
    /// <summary>Gets whether the controller currently has a mount.</summary>
    bool IsMounted { get; }

    /// <summary>Sets the mounted state without referencing a Godot node.</summary>
    /// <param name="mounted">New mounted state.</param>
    void SetMounted(bool mounted);

    /// <summary>Gets the locomotion multiplier supplied by the mount adapter.</summary>
    /// <returns>A positive locomotion multiplier.</returns>
    float GetLocomotionMultiplier();
}
