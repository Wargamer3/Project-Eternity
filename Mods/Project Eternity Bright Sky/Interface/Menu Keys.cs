using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;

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
        public static bool IsPreviousPressed()
        {
            return InputHelper.InputLButtonPressed() || KeyboardHelper.KeyPressed(L2Key);
        }

        /// <summary>
        /// R1 or R2 pressed this frame.
        /// </summary>
        public static bool IsNextPressed()
        {
            return InputHelper.InputRButtonPressed() || KeyboardHelper.KeyPressed(R2Key);
        }

        /// <summary>
        /// L1 or L2 held.
        /// </summary>
        public static bool IsPreviousHeld()
        {
            return InputHelper.InputLButtonHold() || KeyboardHelper.KeyHold(L2Key);
        }

        /// <summary>
        /// R1 or R2 held.
        /// </summary>
        public static bool IsNextHeld()
        {
            return InputHelper.InputRButtonHold() || KeyboardHelper.KeyHold(R2Key);
        }
    }
}
