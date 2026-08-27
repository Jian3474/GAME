namespace Riftborn.Core.Run
{
    /// <summary>
    /// Supplies the encounters a run works through.
    /// </summary>
    /// <remarks>
    /// The seam that keeps the board system out of the run controller. Today
    /// <see cref="LinearEncounterSource"/> hands out a fixed ladder; the dice-driven board
    /// becomes a second implementation, and endless mode a third that never reports a final
    /// encounter. None of them require a change to battle, drafting or rewards.
    /// </remarks>
    public interface IEncounterSource
    {
        /// <summary>Number of encounters, or -1 when endless.</summary>
        int Count { get; }

        RunEncounter GetEncounter(int index);

        bool IsFinalEncounter(int index);
    }
}
