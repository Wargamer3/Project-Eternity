using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What one of the players holds: the keyboard, a pad whose buttons stand for the same keys, or both. It answers as the engine's own helpers do for
    /// the keyboard alone.
    /// </summary>
    public class PlayerPad
    {
        private const int FirstPress = 1;
        private const int SecondPress = 50;
        private const int ThirdPress = 80;
        private const int FourthPress = 110;
        private const int LastPress = 140;
        private const int PadCount = 4;

        /// <summary>
        /// The first pad is already read as the keyboard, as on the Xbox.
        /// </summary>
        public static bool IsFirstPadOnKeyboard;

        /// <summary>
        /// The first player's; the second only has a pad.
        /// </summary>
        public readonly bool HasKeyboard;

        /// <summary>
        /// The pad whose buttons are read, when there is one.
        /// </summary>
        public bool HasController;
        public PlayerIndex Controller;

        /// <summary>
        /// The first pad's stick moves the player with the keyboard, unless that pad is the other player's.
        /// </summary>
        public bool IsFirstStickRead;

        /// <summary>
        /// The other player's pad, while both read the same scene on the whole screen, or null.
        /// </summary>
        public PlayerPad Helper;

        private readonly PadKeys ButtonKeys;
        private readonly List<Keys> ListHeldKey;
        private readonly Dictionary<Keys, int> DicHeldFrames;
        private ControllerHelper ButtonReader;

        /// <summary>
        /// The cross's up (-1) or down (1) held this frame, 0 for neither, and whether it was already before.
        /// </summary>
        private int CrossStep;
        private bool IsCrossNew;

        public PlayerPad(bool HasKeyboard, PadKeys ButtonKeys)
        {
            this.HasKeyboard = HasKeyboard;
            HasController = false;
            Controller = PlayerIndex.One;
            IsFirstStickRead = HasKeyboard;
            Helper = null;
            this.ButtonKeys = ButtonKeys;
            ListHeldKey = new List<Keys>();
            DicHeldFrames = new Dictionary<Keys, int>();
            ButtonReader = null;
            CrossStep = 0;
            IsCrossNew = false;
        }

        public void SetController(PlayerIndex NewController)
        {
            HasController = true;
            Controller = NewController;
            ButtonReader = new ControllerHelper(NewController);
            // What is held now, such as the button that called the player in, is not pressed for the game.
            ButtonReader.Update();
            Update();
        }

        public void RemoveController()
        {
            HasController = false;
            ButtonReader = null;
            DicHeldFrames.Clear();
        }

        /// <summary>
        /// Once a frame: how long each key the pad stands for has been held.
        /// </summary>
        public void Update()
        {
            UpdateCross();
            ListHeldKey.Clear();
            if (HasController)
            {
                ButtonReader.Update();
                ButtonKeys.AddHeldKeys(ButtonReader, ListHeldKey);
            }

            List<Keys> ListReleasedKey = new List<Keys>();
            foreach (Keys CountedKey in DicHeldFrames.Keys)
            {
                if (!ListHeldKey.Contains(CountedKey))
                {
                    ListReleasedKey.Add(CountedKey);
                }
            }

            foreach (Keys ReleasedKey in ListReleasedKey)
            {
                DicHeldFrames.Remove(ReleasedKey);
            }

            for (int K = 0; K < ListHeldKey.Count; ++K)
            {
                // The cross and the stick may hold the same key.
                if (ListHeldKey.IndexOf(ListHeldKey[K]) == K)
                {
                    DicHeldFrames[ListHeldKey[K]] = GetHeldFrames(ListHeldKey[K]) + 1;
                }
            }
        }

        /// <summary>
        /// The cross alone, which the keys mix with the stick.
        /// </summary>
        private void UpdateCross()
        {
            int NewStep = 0;
            if (HasController)
            {
                NewStep = GetCrossStep(Controller);
            }
            else if (IsFirstStickRead)
            {
                NewStep = GetCrossStep(PlayerIndex.One);
            }

            IsCrossNew = NewStep != CrossStep;
            CrossStep = NewStep;
        }

        private static int GetCrossStep(PlayerIndex ReadPad)
        {
            GamePadDPad Cross = GamePad.GetState(ReadPad).DPad;
            if (Cross.Up == ButtonState.Pressed)
            {
                return -1;
            }

            if (Cross.Down == ButtonState.Pressed)
            {
                return 1;
            }

            return 0;
        }

        public bool IsCrossHeld
        {
            get
            {
                return CrossStep != 0;
            }
        }

        /// <summary>
        /// Up (-1) or down (1) pressed this frame on the cross, or Page Up and Page Down on the keyboard, whose arrows walk; 0 for none.
        /// </summary>
        public int GetElementStep()
        {
            if (IsCrossNew && CrossStep != 0)
            {
                return CrossStep;
            }

            if (HasKeyboard && KeyboardHelper.KeyPressed(Keys.PageUp))
            {
                return -1;
            }

            if (HasKeyboard && KeyboardHelper.KeyPressed(Keys.PageDown))
            {
                return 1;
            }

            return 0;
        }

        private int GetHeldFrames(Keys Key)
        {
            int HeldFrames;
            if (DicHeldFrames.TryGetValue(Key, out HeldFrames))
            {
                return HeldFrames;
            }

            return 0;
        }

        /// <summary>
        /// KeyboardHelper's presses: at once, then faster and faster while the key is held.
        /// </summary>
        private bool IsPadPressed(Keys Key)
        {
            int HeldFrames = GetHeldFrames(Key);
            if (HeldFrames == 0)
            {
                return false;
            }

            if (HeldFrames <= SecondPress)
            {
                return HeldFrames == FirstPress || HeldFrames == SecondPress;
            }

            if (HeldFrames <= ThirdPress)
            {
                return HeldFrames % 10 == 0;
            }

            if (HeldFrames <= FourthPress)
            {
                return HeldFrames % 5 == 0;
            }

            return HeldFrames > LastPress || HeldFrames % 2 == 0;
        }

        private bool IsPadHeld(Keys Key)
        {
            return GetHeldFrames(Key) > 0;
        }

        public bool KeyPressed(Keys Key)
        {
            return (HasKeyboard && KeyboardHelper.KeyPressed(Key)) || GetHeldFrames(Key) == FirstPress || (Helper != null && Helper.KeyPressed(Key));
        }

        public bool KeyHold(Keys Key)
        {
            return (HasKeyboard && KeyboardHelper.KeyHold(Key)) || IsPadHeld(Key) || (Helper != null && Helper.KeyHold(Key));
        }

        public bool InputLeftPressed()
        {
            return (HasKeyboard && InputHelper.InputLeftPressed()) || IsPadPressed(Keys.Left) || (Helper != null && Helper.InputLeftPressed());
        }

        public bool InputRightPressed()
        {
            return (HasKeyboard && InputHelper.InputRightPressed()) || IsPadPressed(Keys.Right) || (Helper != null && Helper.InputRightPressed());
        }

        public bool InputUpPressed()
        {
            return (HasKeyboard && InputHelper.InputUpPressed()) || IsPadPressed(Keys.Up) || (Helper != null && Helper.InputUpPressed());
        }

        public bool InputDownPressed()
        {
            return (HasKeyboard && InputHelper.InputDownPressed()) || IsPadPressed(Keys.Down) || (Helper != null && Helper.InputDownPressed());
        }

        public bool InputConfirmPressed()
        {
            return (HasKeyboard && InputHelper.InputConfirmPressed()) || IsPadPressed(Keys.X) || (Helper != null && Helper.InputConfirmPressed());
        }

        public bool InputCancelPressed()
        {
            return (HasKeyboard && InputHelper.InputCancelPressed()) || IsPadPressed(Keys.Z) || (Helper != null && Helper.InputCancelPressed());
        }

        public bool InputCommand1Pressed()
        {
            return (HasKeyboard && InputHelper.InputCommand1Pressed()) || IsPadPressed(Keys.A) || (Helper != null && Helper.InputCommand1Pressed());
        }

        public bool InputCommand2Pressed()
        {
            return (HasKeyboard && InputHelper.InputCommand2Pressed()) || IsPadPressed(Keys.S) || (Helper != null && Helper.InputCommand2Pressed());
        }

        public bool InputLButtonPressed()
        {
            return (HasKeyboard && InputHelper.InputLButtonPressed()) || IsPadPressed(Keys.D) || (Helper != null && Helper.InputLButtonPressed());
        }

        public bool InputRButtonPressed()
        {
            return (HasKeyboard && InputHelper.InputRButtonPressed()) || IsPadPressed(Keys.C) || (Helper != null && Helper.InputRButtonPressed());
        }

        public bool InputSkipPressed()
        {
            return (HasKeyboard && InputHelper.InputSkipPressed()) || IsPadPressed(Keys.Enter) || (Helper != null && Helper.InputSkipPressed());
        }

        public bool InputLeftHold()
        {
            return (HasKeyboard && InputHelper.InputLeftHold()) || IsPadHeld(Keys.Left) || (Helper != null && Helper.InputLeftHold());
        }

        public bool InputRightHold()
        {
            return (HasKeyboard && InputHelper.InputRightHold()) || IsPadHeld(Keys.Right) || (Helper != null && Helper.InputRightHold());
        }

        public bool InputUpHold()
        {
            return (HasKeyboard && InputHelper.InputUpHold()) || IsPadHeld(Keys.Up) || (Helper != null && Helper.InputUpHold());
        }

        public bool InputDownHold()
        {
            return (HasKeyboard && InputHelper.InputDownHold()) || IsPadHeld(Keys.Down) || (Helper != null && Helper.InputDownHold());
        }

        public bool InputConfirmHold()
        {
            return (HasKeyboard && InputHelper.InputConfirmHold()) || IsPadHeld(Keys.X) || (Helper != null && Helper.InputConfirmHold());
        }

        public bool InputCancelHold()
        {
            return (HasKeyboard && InputHelper.InputCancelHold()) || IsPadHeld(Keys.Z) || (Helper != null && Helper.InputCancelHold());
        }

        public bool InputCommand1Hold()
        {
            return (HasKeyboard && InputHelper.InputCommand1Hold()) || IsPadHeld(Keys.A) || (Helper != null && Helper.InputCommand1Hold());
        }

        public bool InputCommand2Hold()
        {
            return (HasKeyboard && InputHelper.InputCommand2Hold()) || IsPadHeld(Keys.S) || (Helper != null && Helper.InputCommand2Hold());
        }

        public bool InputSkipHold()
        {
            return (HasKeyboard && InputHelper.InputSkipHold()) || IsPadHeld(Keys.Enter) || (Helper != null && Helper.InputSkipHold());
        }

        public bool InputLButtonHold()
        {
            return (HasKeyboard && InputHelper.InputLButtonHold()) || IsPadHeld(Keys.D) || (Helper != null && Helper.InputLButtonHold());
        }

        public bool InputRButtonHold()
        {
            return (HasKeyboard && InputHelper.InputRButtonHold()) || IsPadHeld(Keys.C) || (Helper != null && Helper.InputRButtonHold());
        }

        /// <summary>
        /// The keys only a keyboard has: another floor and leaving the game.
        /// </summary>
        public bool IsNewFloorPressed()
        {
            return HasKeyboard && !IsFirstPadOnKeyboard && InputHelper.InputCommand1Pressed();
        }

        public bool IsLeavePressed()
        {
            return HasKeyboard && !IsFirstPadOnKeyboard && InputHelper.InputCancelPressed();
        }

        /// <summary>
        /// The left stick, right and up, no longer than 1.
        /// </summary>
        public Vector2 GetMove()
        {
            Vector2 Stick = Vector2.Zero;
            if (HasController)
            {
                Stick = PadStick.GetMove(Controller);
            }

            if (Stick == Vector2.Zero && IsFirstStickRead)
            {
                Stick = PadStick.GetMove();
            }

            if (Stick == Vector2.Zero && Helper != null)
            {
                Stick = Helper.GetMove();
            }

            return Stick;
        }

        /// <summary>
        /// The right stick, right and up, no longer than 1.
        /// </summary>
        public Vector2 GetLook()
        {
            Vector2 Stick = Vector2.Zero;
            if (HasController)
            {
                Stick = PadStick.GetLook(Controller);
            }

            if (Stick == Vector2.Zero && IsFirstStickRead)
            {
                Stick = PadStick.GetLook();
            }

            if (Stick == Vector2.Zero && Helper != null)
            {
                Stick = Helper.GetLook();
            }

            return Stick;
        }

        /// <summary>
        /// The pad whose Start asks for a second player, or false. The one the first player holds does not.
        /// </summary>
        public static bool FindJoiningPad(PlayerPad FirstPad, out PlayerIndex JoiningPad)
        {
            JoiningPad = PlayerIndex.One;
            for (int P = 0; P < PadCount; ++P)
            {
                PlayerIndex AskingPad = (PlayerIndex)P;
                bool IsFirstPlayers = (FirstPad.HasController && FirstPad.Controller == AskingPad) || (IsFirstPadOnKeyboard && AskingPad == PlayerIndex.One);
                if (!IsFirstPlayers && GamePad.GetState(AskingPad).IsButtonDown(Buttons.Start))
                {
                    JoiningPad = AskingPad;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The first player takes the first pad the second one left, if there is another.
        /// </summary>
        public void TakeOtherPad(PlayerIndex SecondPad)
        {
            IsFirstStickRead = IsFirstPadOnKeyboard || SecondPad != PlayerIndex.One;
            if (IsFirstPadOnKeyboard)
            {
                return;
            }

            for (int P = 0; P < PadCount; ++P)
            {
                PlayerIndex FreePad = (PlayerIndex)P;
                if (FreePad != SecondPad && GamePad.GetState(FreePad).IsConnected)
                {
                    SetController(FreePad);
                    return;
                }
            }
        }

        /// <summary>
        /// Alone again: the keyboard and the first stick.
        /// </summary>
        public void ReturnPads()
        {
            RemoveController();
            IsFirstStickRead = HasKeyboard;
        }
    }
}
