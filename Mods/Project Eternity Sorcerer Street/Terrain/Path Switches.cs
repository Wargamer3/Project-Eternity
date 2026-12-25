using System.IO;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// State of the path switches during a match. They all change together.
    /// </summary>
    public class PathSwitches
    {
        private const int RoundsBeforeFirstChange = 5;
        private const int RoundsBetweenChanges = 4;

        public bool OpensSecondExit;
        public int RemainingRounds;
        public bool ChangedThisRound;//Announced with the start of the round.

        public PathSwitches()
        {
            OpensSecondExit = false;
            RemainingRounds = RoundsBeforeFirstChange;
        }

        public void SetOpenExit(bool OpensSecondExit)
        {
            this.OpensSecondExit = OpensSecondExit;
            RemainingRounds = RoundsBetweenChanges;
        }

        public void StartRound()
        {
            RemainingRounds--;
            ChangedThisRound = RemainingRounds == 0;
            if (ChangedThisRound)
            {
                SetOpenExit(!OpensSecondExit);
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(OpensSecondExit);
            BW.Write(RemainingRounds);
        }

        public void Load(BinaryReader BR)
        {
            OpensSecondExit = BR.ReadBoolean();
            RemainingRounds = BR.ReadInt32();
        }
    }
}
