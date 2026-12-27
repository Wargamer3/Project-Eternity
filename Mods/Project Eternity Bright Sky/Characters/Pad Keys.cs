using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The keys each button of the pad stands for in one of the games: the PlayStation 2's buttons at the same places, A for the cross.
    /// </summary>
    public class PadKeys
    {
        /// <summary>
        /// How far a stick is pushed to count as an arrow or a key.
        /// </summary>
        private const float StickThreshold = 0.5f;

        private readonly List<Buttons> ListButton;
        private readonly List<Keys> ListKey;
        private readonly bool IsCameraOnKeys;

        private PadKeys(bool IsCameraOnKeys)
        {
            this.IsCameraOnKeys = IsCameraOnKeys;
            ListButton = new List<Buttons>();
            ListKey = new List<Keys>();
            Add(Buttons.DPadUp, Keys.Up);
            Add(Buttons.DPadDown, Keys.Down);
            Add(Buttons.DPadLeft, Keys.Left);
            Add(Buttons.DPadRight, Keys.Right);
            Add(Buttons.A, Keys.X);
            Add(Buttons.B, Keys.Z);
            Add(Buttons.LeftShoulder, Keys.D);
            Add(Buttons.RightShoulder, Keys.C);
            Add(Buttons.Start, Keys.Enter);
        }

        /// <summary>
        /// Dark Cloud: the square uses the item in hand, the triangle opens the menu, Select changes the character in a dungeon and builds in a town. The
        /// game reads the right stick itself.
        /// </summary>
        public static PadKeys CreateDarkCloud()
        {
            PadKeys NewKeys = new PadKeys(false);
            NewKeys.Add(Buttons.X, Keys.A);
            NewKeys.Add(Buttons.Y, Keys.S);
            NewKeys.Add(Buttons.LeftTrigger, Keys.F);
            NewKeys.Add(Buttons.RightTrigger, Keys.V);
            NewKeys.Add(Buttons.Back, Keys.Q);
            NewKeys.Add(Buttons.Back, Keys.G);
            return NewKeys;
        }

        /// <summary>
        /// Dark Cloud 2: the circle also locks on, the triangle opens the menu, Select changes the map in a dungeon and builds in a village, the sticks'
        /// buttons change the character and ride the ridepod.
        /// </summary>
        public static PadKeys CreateDarkCloud2()
        {
            PadKeys NewKeys = new PadKeys(true);
            NewKeys.Add(Buttons.B, Keys.F);
            NewKeys.Add(Buttons.X, Keys.S);
            NewKeys.Add(Buttons.Y, Keys.W);
            NewKeys.Add(Buttons.Y, Keys.A);
            NewKeys.Add(Buttons.LeftTrigger, Keys.I);
            NewKeys.Add(Buttons.RightTrigger, Keys.T);
            NewKeys.Add(Buttons.Back, Keys.Tab);
            NewKeys.Add(Buttons.Back, Keys.G);
            NewKeys.Add(Buttons.LeftStick, Keys.V);
            NewKeys.Add(Buttons.RightStick, Keys.B);
            return NewKeys;
        }

        private void Add(Buttons NewButton, Keys NewKey)
        {
            ListButton.Add(NewButton);
            ListKey.Add(NewKey);
        }

        /// <summary>
        /// Adds the keys held on the pad to those held on a keyboard. The left stick is the arrows too, for the menus.
        /// </summary>
        public void AddHeldKeys(ControllerHelper Controller, List<Keys> ListHeldKey)
        {
            for (int B = 0; B < ListButton.Count; ++B)
            {
                if (Controller.IsButtonDown(ListButton[B]))
                {
                    ListHeldKey.Add(ListKey[B]);
                }
            }

            AddStickKeys(Controller.LeftStickPosition(), Keys.Left, Keys.Right, Keys.Down, Keys.Up, ListHeldKey);
            if (IsCameraOnKeys)
            {
                AddStickKeys(Controller.RightStickPosition(), Keys.Q, Keys.E, Keys.PageDown, Keys.PageUp, ListHeldKey);
            }
        }

        private static void AddStickKeys(Vector2 Stick, Keys LeftKey, Keys RightKey, Keys DownKey, Keys UpKey, List<Keys> ListHeldKey)
        {
            if (Stick.X < -StickThreshold)
            {
                ListHeldKey.Add(LeftKey);
            }
            else if (Stick.X > StickThreshold)
            {
                ListHeldKey.Add(RightKey);
            }

            if (Stick.Y < -StickThreshold)
            {
                ListHeldKey.Add(DownKey);
            }
            else if (Stick.Y > StickThreshold)
            {
                ListHeldKey.Add(UpKey);
            }
        }
    }
}
