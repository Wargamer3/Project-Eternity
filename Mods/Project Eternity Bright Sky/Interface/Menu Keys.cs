using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The keys that turn the menus' pages. The game takes L2 as L1 and R2 as R1 in every menu; the input helper has no button for L2 and R2, so the
    /// F and V keys stand in, next to L1's D and R1's C. The name board alone gives them something of their own.
    /// </summary>
    public static class MenuKeys
    {
        public const Keys L2Key = Keys.F;
        public const Keys R2Key = Keys.V;

        /// <summary>
        /// L1 or L2 pressed this frame.
        /// </summary>
        public static bool IsPreviousPressed(PlayerPad Pad)
        {
            return Pad.InputLButtonPressed() || Pad.KeyPressed(L2Key);
        }

        /// <summary>
        /// R1 or R2 pressed this frame.
        /// </summary>
        public static bool IsNextPressed(PlayerPad Pad)
        {
            return Pad.InputRButtonPressed() || Pad.KeyPressed(R2Key);
        }

        /// <summary>
        /// L1 or L2 held.
        /// </summary>
        public static bool IsPreviousHeld(PlayerPad Pad)
        {
            return Pad.InputLButtonHold() || Pad.KeyHold(L2Key);
        }

        /// <summary>
        /// R1 or R2 held.
        /// </summary>
        public static bool IsNextHeld(PlayerPad Pad)
        {
            return Pad.InputRButtonHold() || Pad.KeyHold(R2Key);
        }
    }
}
