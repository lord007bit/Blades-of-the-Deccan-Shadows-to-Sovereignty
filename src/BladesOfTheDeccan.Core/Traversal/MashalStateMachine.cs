namespace BladesOfTheDeccan.Core.Traversal;

/// <summary>Small deterministic state foundation for mashal toggling and extinguishing.</summary>
public sealed class MashalStateMachine
{
    /// <summary>Gets the current mashal state.</summary>
    public MashalState State { get; private set; } = MashalState.Extinguished;

    /// <summary>Gets whether the mashal is currently lit.</summary>
    public bool IsLit => State == MashalState.Lit;

    /// <summary>Toggles between lit and extinguished.</summary>
    /// <returns>The new IsLit value.</returns>
    public bool Toggle()
    {
        State = IsLit ? MashalState.Extinguished : MashalState.Lit;
        return IsLit;
    }

    /// <summary>Lights the mashal without changing other state.</summary>
    public void Light() => State = MashalState.Lit;

    /// <summary>Extinguishes the mashal without changing other state.</summary>
    public void Extinguish() => State = MashalState.Extinguished;
}
