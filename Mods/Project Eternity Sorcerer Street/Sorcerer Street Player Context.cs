using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetPlayerContext
    {
        public FormulaParser ActiveParser;

        public Player ActivePlayer;
        public int ActivePlayerIndex;
        public bool MovementStopRequested;

        public SorcererStreetPlayerContext()
        {
        }

        public SorcererStreetPlayerContext(SorcererStreetBattleContext GlobalContext)
            : this()
        {
        }

        public void Reset()
        {
            ActivePlayer = null;
            ActivePlayerIndex = -1;
        }

        public void SetPlayer(int ActivePlayerIndex, Player ActivePlayer)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ActivePlayer = ActivePlayer;
        }

        public void StopPlayer()
        {
            MovementStopRequested = true;
        }
    }
}
