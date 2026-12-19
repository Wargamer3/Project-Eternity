using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What a local player drives with: the keyboard, a game pad, or both. Alone, the player has the keyboard and the first pad.
    /// In a split screen, the second player has the pad that pressed Start to join, as the original gives the second player controller
    /// the pad GamepadIdHelper read, and the first player keeps the keyboard and the first pad unless the second player took it.
    /// </summary>
    public class RacingPlayerInput
    {
        public readonly bool HasKeyboard;
        public readonly bool HasPad;
        public readonly ControllerHelper Pad;

        public RacingPlayerInput(bool HasKeyboard, bool HasPad, PlayerIndex PadIndex)
        {
            this.HasKeyboard = HasKeyboard;
            this.HasPad = HasPad;
            Pad = new ControllerHelper(PadIndex);
        }

        /// <summary>
        /// A player racing alone, with the keyboard and the first pad.
        /// </summary>
        public static RacingPlayerInput GetSoloInput()
        {
            return new RacingPlayerInput(true, true, PlayerIndex.One);
        }

        /// <summary>
        /// The first player of a split screen, with the keyboard and the first pad unless the second player joined with it.
        /// </summary>
        public static RacingPlayerInput GetFirstSplitScreenInput(PlayerIndex SecondPlayerPadIndex)
        {
            return new RacingPlayerInput(true, SecondPlayerPadIndex != PlayerIndex.One, PlayerIndex.One);
        }

        /// <summary>
        /// The second player of a split screen, with the pad it joined with.
        /// </summary>
        public static RacingPlayerInput GetSecondSplitScreenInput(PlayerIndex SecondPlayerPadIndex)
        {
            return new RacingPlayerInput(false, true, SecondPlayerPadIndex);
        }

        public void Update()
        {
            Pad.Update();
        }

        public bool IsPadConnected()
        {
            return HasPad && Pad.IsConnected;
        }

        public bool IsPausePressed()
        {
            if (HasKeyboard && KeyboardHelper.KeyPressed(RacingPauseScreen.PauseKey))
            {
                return true;
            }

            return HasPad && Pad.IsButtonPressed(Buttons.Start);
        }

        /// <summary>
        /// The player's confirm: the keyboard's, or A released on the pad, as the split screen's lap times read their owner's A.
        /// </summary>
        public bool IsConfirmPressed()
        {
            if (HasKeyboard && InputHelper.InputConfirmPressed())
            {
                return true;
            }

            return HasPad && Pad.IsButtonReleased(Buttons.A);
        }
    }
}
