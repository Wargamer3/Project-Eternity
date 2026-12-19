namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// An engine the bots of a roster take once the race's difficulty blending passes RequiredBlending, the original's FIAIProfileList Engines entry.
    /// Level is the engine's place in its vehicle's engines, the original's EngineUpgrade_Level.
    /// </summary>
    public class RacingBotRosterEngine
    {
        public readonly int Level;
        public readonly float RequiredBlending;

        public RacingBotRosterEngine(int Level, float RequiredBlending)
        {
            this.Level = Level;
            this.RequiredBlending = RequiredBlending;
        }
    }
}
