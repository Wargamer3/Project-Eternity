using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A player of this screen racing a series, the original's player one or two of FICupModeInfo: the pilot's name, the inputs, the craft chosen for
    /// all the events, and once the first event is over the pilot's series results and the place of each event, as m_iPlayer1EventRanks and
    /// m_iPlayer2EventRanks keep them.
    /// </summary>
    public class RacingCareerSeriesPlayer
    {
        public readonly string PilotName;
        public readonly RacingPlayerInput Input;
        /// <summary>
        /// The player's place in each finished event, from 1.
        /// </summary>
        public readonly List<int> ListEventPlace;
        public RacingCraft Craft;
        /// <summary>
        /// Set by the first event's results, null before.
        /// </summary>
        public RacingCareerSeriesPilot Pilot;

        public RacingCareerSeriesPlayer(string PilotName, RacingPlayerInput Input)
        {
            this.PilotName = PilotName;
            this.Input = Input;
            ListEventPlace = new List<int>();
            Craft = new RacingCraft();
            Pilot = null;
        }

        /// <summary>
        /// A player racing the series alone, with the keyboard and the first pad.
        /// </summary>
        public static List<RacingCareerSeriesPlayer> GetSoloPlayers()
        {
            List<RacingCareerSeriesPlayer> ListSoloPlayer = new List<RacingCareerSeriesPlayer>();
            ListSoloPlayer.Add(new RacingCareerSeriesPlayer(RacingMap.PlayerPilotName, RacingPlayerInput.GetSoloInput()));
            return ListSoloPlayer;
        }

        /// <summary>
        /// Two players racing the series on a split screen, the second with the pad it joined with.
        /// </summary>
        public static List<RacingCareerSeriesPlayer> GetSplitScreenPlayers(PlayerIndex SecondPlayerPadIndex)
        {
            List<RacingCareerSeriesPlayer> ListSplitScreenPlayer = new List<RacingCareerSeriesPlayer>();
            ListSplitScreenPlayer.Add(new RacingCareerSeriesPlayer(RacingMap.PlayerPilotName, RacingPlayerInput.GetFirstSplitScreenInput(SecondPlayerPadIndex)));
            ListSplitScreenPlayer.Add(new RacingCareerSeriesPlayer(RaceLocalPlayer.SecondPlayerPilotName, RacingPlayerInput.GetSecondSplitScreenInput(SecondPlayerPadIndex)));
            return ListSplitScreenPlayer;
        }
    }
}
