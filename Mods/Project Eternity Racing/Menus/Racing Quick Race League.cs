using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A league of the quick race: the bots' difficulty, its name in the league box and its badge.
    /// </summary>
    public class RacingQuickRaceLeague
    {
        public readonly BotDifficultyConstants.Difficulties Difficulty;
        public readonly string Name;
        public readonly Texture2D sprBadge;

        public RacingQuickRaceLeague(BotDifficultyConstants.Difficulties Difficulty, string Name, Texture2D sprBadge)
        {
            this.Difficulty = Difficulty;
            this.Name = Name;
            this.sprBadge = sprBadge;
        }
    }
}
