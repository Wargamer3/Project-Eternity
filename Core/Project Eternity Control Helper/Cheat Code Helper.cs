using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;

namespace ProjectEternity.Core.ControlHelper
{
    public static class CheatCodeHelper
    {
        public static List<Keys> ListInput;
        public static List<Keys> KonamiCode;
        private static long TimeSinceLastInput;

        static CheatCodeHelper()
        {
            ListInput = new List<Keys>();
            KonamiCode = new List<Keys>() { Keys.Up, Keys.Up, Keys.Down, Keys.Down, Keys.Left, Keys.Right, Keys.Left, Keys.Right, Keys.B, Keys.A };
        }


        public static void Update(GameTime gameTime)
        {
            TimeSinceLastInput += gameTime.ElapsedGameTime.Milliseconds;

            foreach (Keys PressedKey in KeyboardHelper.PlayerState.GetPressedKeys())
            {
                if (KeyboardHelper.PlayerStateLast.IsKeyUp(PressedKey))
                {
                    ListInput.Add(PressedKey);
                    TimeSinceLastInput = 0;
                }
            }
            if (TimeSinceLastInput > 1000)
            {
                ListInput.Clear();
            }
        }
    }
}
