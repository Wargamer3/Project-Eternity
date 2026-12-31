using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class GamepadInput : PlayerInput
    {
        const float Dead = 0.5f;
        public const Buttons ConfirmButton = Buttons.X;
        public const Buttons CancelButton = Buttons.B;
        public const Buttons LButton = Buttons.LeftTrigger;
        public const Buttons RButton = Buttons.RightTrigger;
        // Held, it opens the wheel of the shortcuts and turns the other buttons into them.
        private const Buttons WheelButton = Buttons.RightShoulder;
        // The sticks steer from this far on in an action fight.
        private const float StickDeadZone = .2f;
        // The button of each shortcut, in order.
        private static readonly Buttons[] ArrayShortcutButton = new Buttons[]
        {
            Buttons.A, Buttons.B, Buttons.X, Buttons.Y, Buttons.DPadUp, Buttons.DPadRight, Buttons.DPadDown, Buttons.DPadLeft,
        };

        internal readonly ControllerHelper Pad;
        bool WasLeft;
        bool WasRight;
        bool WasUp;
        bool WasDown;

        public GamepadInput(ControllerHelper Pad)
        {
            this.Pad = Pad;
        }

        public bool PreviousPressed()
        {
            return Pad != null && Pad.IsButtonPressed(LButton);
        }

        public bool NextPressed()
        {
            return Pad != null && Pad.IsButtonPressed(RButton);
        }

        public bool PausePressed()
        {
            return Pad != null && Pad.IsButtonPressed(Buttons.Y);
        }

        public bool AttackPressed()
        {
            return Pad != null && Pad.IsButtonPressed(Buttons.LeftShoulder);
        }

        // Adds the commands of the pad to those of the frame.
        public void ReadActionInput(ActionInput Input)
        {
            if (Pad == null)
            {
                return;
            }

            if (Stick().LengthSquared() > StickDeadZone * StickDeadZone)
            {
                Input.Move = Stick();
            }

            ReadWheelInput(Input.Wheel);
            // The stick that turns the camera aims the wheel while it is open.
            if (!Pad.IsButtonDown(WheelButton) && Pad.RightStickPosition().LengthSquared() > StickDeadZone * StickDeadZone)
            {
                Input.Look = Pad.RightStickPosition();
            }

            Input.Sprints |= Pad.IsButtonDown(Buttons.LeftStick);
            Input.Attacks |= AttackPressed();
            Input.Guards |= Pad.IsButtonDown(Buttons.LeftTrigger);
            Input.SwitchesTarget |= Pad.IsButtonPressed(Buttons.RightStick);
            Input.OpensShortcuts |= ShortcutChoicePressed();
            // The other buttons are the shortcuts while the right shoulder is held.
            if (!Pad.IsButtonDown(WheelButton))
            {
                Input.Dodges |= Pad.IsButtonPressed(Buttons.B);
                Input.TakesStairs |= Pad.IsButtonPressed(Buttons.A);
                if (Pad.IsButtonPressed(Buttons.DPadLeft))
                {
                    Input.CharacterStep = -1;
                }
                else if (Pad.IsButtonPressed(Buttons.DPadRight))
                {
                    Input.CharacterStep = 1;
                }

                ReadPartyOrder(Input);
                return;
            }

            for (int B = 0; B < ArrayShortcutButton.Length; B++)
            {
                if (Pad.IsButtonPressed(ArrayShortcutButton[B]))
                {
                    Input.Shortcut = B;
                }
            }
        }

        public bool ShortcutChoicePressed()
        {
            return Pad != null && Pad.IsButtonPressed(Buttons.Back);
        }

        // Adds what the pad asks of a wheel to what the other devices of the player ask.
        public void ReadWheelInput(WheelInput Input)
        {
            if (Pad == null || !Pad.IsButtonDown(WheelButton))
            {
                return;
            }

            Input.IsHeld = true;
            Input.Aim = Pad.RightStickPosition();
            Input.Cancels |= Pad.IsButtonPressed(CancelButton);
            Input.PressesLeft |= Pad.IsButtonPressed(Buttons.DPadLeft);
            Input.PressesDown |= Pad.IsButtonPressed(Buttons.DPadDown);
            Input.PressesRight |= Pad.IsButtonPressed(Buttons.DPadRight);
        }

        private void ReadPartyOrder(ActionInput Input)
        {
            if (Pad.IsButtonPressed(Buttons.Y))
            {
                Input.PartyOrder = ActionOrders.Orders.AttackTarget;
            }
            else if (Pad.IsButtonPressed(Buttons.X))
            {
                Input.PartyOrder = ActionOrders.Orders.StayClose;
            }
            else if (Pad.IsButtonPressed(Buttons.DPadDown))
            {
                Input.PartyOrder = ActionOrders.Orders.FallBack;
            }
            else if (Pad.IsButtonPressed(Buttons.DPadUp))
            {
                Input.PartyOrder = ActionOrders.Orders.FightFreely;
            }
        }

        public bool JumpHeld()
        {
            return Pad != null && Pad.IsButtonDown(Buttons.A);
        }

        public bool RunHeld()
        {
            return Pad != null && Pad.IsButtonDown(Buttons.LeftStick);
        }

        public bool CrouchHeld()
        {
            return Pad != null && Pad.IsButtonDown(Buttons.RightStick);
        }

        public bool RollPressed()
        {
            return Pad != null && Pad.IsButtonPressed(Buttons.B);
        }

        public bool TakeCoverPressed()
        {
            return Pad != null && Pad.IsButtonPressed(Buttons.LeftShoulder);
        }

        // The first arena ability on B, the second on the right stick.
        public bool AbilityPressed(int Slot)
        {
            if (Slot == 0)
            {
                return Pad != null && Pad.IsButtonPressed(Buttons.B);
            }

            return Pad != null && Pad.IsButtonPressed(Buttons.RightStick);
        }

        public bool NextDeployablePressed()
        {
            return Pad != null && Pad.IsButtonPressed(Buttons.DPadUp);
        }

        public bool DeployPressed()
        {
            return Pad != null && Pad.IsButtonPressed(Buttons.LeftStick);
        }

        public bool JumpPressed()
        {
            return Pad != null && Pad.IsButtonPressed(Buttons.A);
        }

        public bool BuildPressed()
        {
            return Pad != null && Pad.IsButtonPressed(Buttons.Start);
        }

        public bool SheetPressed()
        {
            return Pad != null && Pad.IsButtonPressed(Buttons.RightShoulder);
        }

        public void Remember()
        {
            WasLeft = InputLeftHold();
            WasRight = InputRightHold();
            WasUp = InputUpHold();
            WasDown = InputDownHold();
        }

        public bool InputLeftPressed()
        {
            return Pressed(Buttons.DPadLeft, InputLeftHold(), WasLeft);
        }

        public bool InputRightPressed()
        {
            return Pressed(Buttons.DPadRight, InputRightHold(), WasRight);
        }

        public bool InputUpPressed()
        {
            return Pressed(Buttons.DPadUp, InputUpHold(), WasUp);
        }

        public bool InputDownPressed()
        {
            return Pressed(Buttons.DPadDown, InputDownHold(), WasDown);
        }

        public bool InputMovePressed()
        {
            return false;
        }

        public bool InputConfirmPressed()
        {
            return Pad != null && Pad.IsButtonPressed(ConfirmButton);
        }

        public bool InputConfirmPressed(float MinX, float MinY, float MaxX, float MaxY)
        {
            return InputConfirmPressed();
        }

        public bool InputCancelPressed()
        {
            return Pad != null && Pad.IsButtonPressed(CancelButton);
        }

        public bool InputCommand1Pressed()
        {
            return false;
        }

        public bool InputCommand2Pressed()
        {
            return false;
        }

        public bool InputLButtonPressed()
        {
            return PreviousPressed();
        }

        public bool InputRButtonPressed()
        {
            return NextPressed();
        }

        public bool InputSkipPressed()
        {
            return false;
        }

        public bool InputLeftHold()
        {
            return Held(Buttons.DPadLeft, Stick().X < -Dead);
        }

        public bool InputRightHold()
        {
            return Held(Buttons.DPadRight, Stick().X > Dead);
        }

        public bool DPadUpHeld()
        {
            return Pad != null && Pad.IsButtonDown(Buttons.DPadUp);
        }

        public bool InputUpHold()
        {
            return Stick().Y > Dead;
        }

        public bool InputDownHold()
        {
            return Held(Buttons.DPadDown, Stick().Y < -Dead);
        }

        public bool InputConfirmHold()
        {
            return Pad != null && Pad.IsButtonDown(ConfirmButton);
        }

        public bool InputCancelHold()
        {
            return Pad != null && Pad.IsButtonDown(CancelButton);
        }

        public bool InputLButtonHold()
        {
            return Pad != null && Pad.IsButtonDown(LButton);
        }

        public bool InputRButtonHold()
        {
            return Pad != null && Pad.IsButtonDown(RButton);
        }

        public bool IsInZone(float MinX, float MinY, float MaxX, float MaxY)
        {
            return false;
        }

        bool Pressed(Buttons Button, bool Hold, bool Was)
        {
            if (Pad != null && Pad.IsButtonPressed(Button))
            {
                return true;
            }

            return Hold && !Was;
        }

        bool Held(Buttons Button, bool Stick)
        {
            if (Stick)
            {
                return true;
            }

            return Pad != null && Pad.IsButtonDown(Button);
        }

        Vector2 Stick()
        {
            if (Pad == null)
            {
                return Vector2.Zero;
            }

            return Pad.LeftStickPosition();
        }
    }

    public class CombinedInput : PlayerInput
    {
        readonly List<PlayerInput> Sources;

        public CombinedInput(List<PlayerInput> Sources)
        {
            if (Sources != null)
            {
                this.Sources = Sources;
            }
            else
            {
                this.Sources = new List<PlayerInput>();
            }
        }

        public bool InputLeftPressed()
        {
            return Any(Source => Source.InputLeftPressed());
        }

        public bool InputRightPressed()
        {
            return Any(Source => Source.InputRightPressed());
        }

        public bool InputUpPressed()
        {
            return Any(Source => Source.InputUpPressed());
        }

        public bool InputDownPressed()
        {
            return Any(Source => Source.InputDownPressed());
        }

        public bool InputMovePressed()
        {
            return Any(Source => Source.InputMovePressed());
        }

        public bool InputConfirmPressed()
        {
            return Any(Source => Source.InputConfirmPressed());
        }

        public bool InputConfirmPressed(float MinX, float MinY, float MaxX, float MaxY)
        {
            return Any(Source => Source.InputConfirmPressed(MinX, MinY, MaxX, MaxY));
        }

        public bool InputCancelPressed()
        {
            return Any(Source => Source.InputCancelPressed());
        }

        public bool InputCommand1Pressed()
        {
            return Any(Source => Source.InputCommand1Pressed());
        }

        public bool InputCommand2Pressed()
        {
            return Any(Source => Source.InputCommand2Pressed());
        }

        public bool InputLButtonPressed()
        {
            return Any(Source => Source.InputLButtonPressed());
        }

        public bool InputRButtonPressed()
        {
            return Any(Source => Source.InputRButtonPressed());
        }

        public bool InputSkipPressed()
        {
            return Any(Source => Source.InputSkipPressed());
        }

        public bool InputLeftHold()
        {
            return Any(Source => Source.InputLeftHold());
        }

        public bool InputRightHold()
        {
            return Any(Source => Source.InputRightHold());
        }

        public bool InputUpHold()
        {
            return Any(Source => Source.InputUpHold());
        }

        public bool InputDownHold()
        {
            return Any(Source => Source.InputDownHold());
        }

        public bool InputConfirmHold()
        {
            return Any(Source => Source.InputConfirmHold());
        }

        public bool InputCancelHold()
        {
            return Any(Source => Source.InputCancelHold());
        }

        public bool InputLButtonHold()
        {
            return Any(Source => Source.InputLButtonHold());
        }

        public bool InputRButtonHold()
        {
            return Any(Source => Source.InputRButtonHold());
        }

        public bool IsInZone(float MinX, float MinY, float MaxX, float MaxY)
        {
            return Any(Source => Source.IsInZone(MinX, MinY, MaxX, MaxY));
        }

        bool Any(System.Func<PlayerInput, bool> Read)
        {
            for (int S = 0; S < Sources.Count; S++)
            {
                if (Sources[S] != null && Read(Sources[S]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
