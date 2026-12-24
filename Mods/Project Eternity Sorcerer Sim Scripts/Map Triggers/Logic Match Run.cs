using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // One match a node of the logic opened. Keeps what set it off, so the graph goes on for the same character and area however long the match lasts.
    public sealed class LogicMatchRun : MatchRun
    {
        private const int WonOutput = 0;
        private const int LostOutput = 1;
        private const int LeftOutput = 2;

        private readonly WorldLogic Logic;
        private readonly MapScript MatchScript;
        private readonly PlayerCharacter MatchCharacter;
        private readonly WorldArea StartingArea;
        private readonly MapInfo StartingChunk;

        public LogicMatchRun(WorldLogic Logic, MapScript MatchScript)
        {
            this.Logic = Logic;
            this.MatchScript = MatchScript;
            MatchCharacter = Logic.EventCharacter;
            StartingArea = Logic.EventArea;
            StartingChunk = Logic.EventChunk;
        }

        public override void Win()
        {
            Logic.ExecuteFollowingScriptsFor(MatchCharacter, StartingArea, StartingChunk, MatchScript, WonOutput);
        }

        public override void Lose()
        {
            Logic.ExecuteFollowingScriptsFor(MatchCharacter, StartingArea, StartingChunk, MatchScript, LostOutput);
        }

        public override void Leave()
        {
            Logic.ExecuteFollowingScriptsFor(MatchCharacter, StartingArea, StartingChunk, MatchScript, LeftOutput);
        }
    }
}
