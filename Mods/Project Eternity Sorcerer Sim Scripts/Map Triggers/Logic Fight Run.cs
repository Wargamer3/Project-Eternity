using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // One fight a node of the logic started. Keeps what set it off, so the graph goes on for the same character and area however long the fight lasts.
    public sealed class LogicFightRun : FightRun
    {
        private const int WonOutput = 0;
        private const int LostOutput = 1;

        private readonly WorldLogic Logic;
        private readonly MapScript FightScript;
        private readonly PlayerCharacter FightingCharacter;
        private readonly WorldArea StartingArea;
        private readonly MapInfo StartingChunk;

        public LogicFightRun(WorldLogic Logic, MapScript FightScript)
        {
            this.Logic = Logic;
            this.FightScript = FightScript;
            FightingCharacter = Logic.EventCharacter;
            StartingArea = Logic.EventArea;
            StartingChunk = Logic.EventChunk;
        }

        public override void Win()
        {
            Logic.ExecuteFollowingScriptsFor(FightingCharacter, StartingArea, StartingChunk, FightScript, WonOutput);
        }

        public override void Lose()
        {
            Logic.ExecuteFollowingScriptsFor(FightingCharacter, StartingArea, StartingChunk, FightScript, LostOutput);
        }
    }
}
