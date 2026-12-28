using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // One habitat a node of the logic opened. The graph goes on for the sorcerer who met its creatures.
    public sealed class LogicHabitatRun : HabitatRun
    {
        private const int CapturedOutput = 0;
        private const int BeatenOutput = 1;
        private const int LostOutput = 2;
        private const int EscapedOutput = 3;

        private readonly WorldLogic Logic;
        private readonly MapScript HabitatScript;
        private readonly Sorcerer VisitingSorcerer;
        private readonly WorldArea Area;

        public LogicHabitatRun(WorldLogic Logic, MapScript HabitatScript, Sorcerer VisitingSorcerer, WorldArea Area)
        {
            this.Logic = Logic;
            this.HabitatScript = HabitatScript;
            this.VisitingSorcerer = VisitingSorcerer;
            this.Area = Area;
        }

        public override void CaptureCreature()
        {
            Follow(CapturedOutput);
        }

        public override void BeatCreature()
        {
            Follow(BeatenOutput);
        }

        public override void LoseFight()
        {
            Follow(LostOutput);
        }

        public override void LetCreatureEscape()
        {
            Follow(EscapedOutput);
        }

        private void Follow(int Output)
        {
            Logic.ExecuteFollowingScriptsFor(VisitingSorcerer.Body, Area, VisitingSorcerer.Body.SharedMapContex.CurrentMapInfo, HabitatScript, Output);
        }
    }
}
