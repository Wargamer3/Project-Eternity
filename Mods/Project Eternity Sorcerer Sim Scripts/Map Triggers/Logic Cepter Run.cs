using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // One Cepter a node of the logic brought into the world. The graph goes on for the sorcerer who dueled them each time a duel ends.
    public sealed class LogicCepterRun : CepterRun
    {
        private const int WonOutput = 0;
        private const int LostOutput = 1;
        private const int LeftOutput = 2;

        private readonly WorldLogic Logic;
        private readonly MapScript CepterScript;
        private readonly Sorcerer Challenger;

        public LogicCepterRun(WorldLogic Logic, MapScript CepterScript, Sorcerer Challenger)
        {
            this.Logic = Logic;
            this.CepterScript = CepterScript;
            this.Challenger = Challenger;
        }

        public override void WinDuel()
        {
            Continue(WonOutput);
        }

        public override void LoseDuel()
        {
            Continue(LostOutput);
        }

        public override void LeaveDuel()
        {
            Continue(LeftOutput);
        }

        private void Continue(int Output)
        {
            Logic.ExecuteFollowingScriptsFor(Challenger.Body, null, Challenger.Body.SharedMapContex.CurrentMapInfo, CepterScript, Output);
        }
    }
}
