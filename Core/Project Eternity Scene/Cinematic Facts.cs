namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What a game knows and a scene doesn't: what the player owns, who leads the party, whether the game was finished. Each game answers with its own names.
    /// </summary>
    public interface ICinematicFacts
    {
        /// <summary>
        /// Whether what that name stands for is true now. It is asked when the scene gets there, and a name the game doesn't know is not true.
        /// </summary>
        bool IsTrue(string FactName);
    }
}
