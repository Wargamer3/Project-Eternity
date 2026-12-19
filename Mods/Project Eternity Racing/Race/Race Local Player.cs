using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A player racing on this screen: the craft chosen, the inputs that drive it, and once the race starts its vehicle and its progress.
    /// A ship that finished without being knocked out is taken over by a bot, which flies it on. In a split screen, the player's end message and lap
    /// times show in the player's view once the player's race ends.
    /// </summary>
    public class RaceLocalPlayer
    {
        public const string SecondPlayerPilotName = "Player 2";

        public readonly RacingCraft Craft;
        public readonly string PilotName;
        public readonly RacingPlayerInput Input;
        public RacingVehicle Vehicle;
        public RaceProgress Progress;
        public bool IsShipTakenOver;
        /// <summary>
        /// Null until the player's race ends in a split screen.
        /// </summary>
        public RacingSplitScreenResults SplitScreenResults;

        public RaceLocalPlayer(RacingCraft Craft, string PilotName, RacingPlayerInput Input)
        {
            this.Craft = Craft;
            this.PilotName = PilotName;
            this.Input = Input;
            Vehicle = null;
            Progress = null;
            IsShipTakenOver = false;
            SplitScreenResults = null;
        }

        /// <summary>
        /// A player racing alone, with the keyboard and the first pad.
        /// </summary>
        public static List<RaceLocalPlayer> GetSoloPlayers(RacingCraft PlayerCraft)
        {
            List<RaceLocalPlayer> ListSoloPlayer = new List<RaceLocalPlayer>();
            ListSoloPlayer.Add(new RaceLocalPlayer(PlayerCraft, RacingMap.PlayerPilotName, RacingPlayerInput.GetSoloInput()));
            return ListSoloPlayer;
        }

        /// <summary>
        /// Two players on a split screen: the second has the pad it joined with, and the first the keyboard and the first pad unless the second took it.
        /// </summary>
        public static List<RaceLocalPlayer> GetSplitScreenPlayers(RacingCraft FirstPlayerCraft, RacingCraft SecondPlayerCraft, PlayerIndex SecondPlayerPadIndex)
        {
            List<RaceLocalPlayer> ListSplitScreenPlayer = new List<RaceLocalPlayer>();
            ListSplitScreenPlayer.Add(new RaceLocalPlayer(FirstPlayerCraft, RacingMap.PlayerPilotName, RacingPlayerInput.GetFirstSplitScreenInput(SecondPlayerPadIndex)));
            ListSplitScreenPlayer.Add(new RaceLocalPlayer(SecondPlayerCraft, SecondPlayerPilotName, RacingPlayerInput.GetSecondSplitScreenInput(SecondPlayerPadIndex)));
            return ListSplitScreenPlayer;
        }

        /// <summary>
        /// The player still races: started, neither finished nor knocked out, and not driven by the bot that takes over a finished ship.
        /// </summary>
        public bool IsRacing()
        {
            return !Progress.IsFinished && !Progress.IsKnockedOut && !IsShipTakenOver;
        }
    }
}
