using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The keyboard and the mouse of a player. The panels are drawn from the corner of the player's pane, so their zones start there too, and the mouse only counts over that pane.
    public class PaneKeyboardInput : PlayerInput
    {
        private readonly PlayerOverseer Owner;

        public PaneKeyboardInput(PlayerOverseer Owner)
        {
            this.Owner = Owner;
        }

        public bool InputLeftPressed()
        {
            return KeyboardHelper.InputLeftPressed();
        }

        public bool InputRightPressed()
        {
            return KeyboardHelper.InputRightPressed();
        }

        public bool InputUpPressed()
        {
            return KeyboardHelper.InputUpPressed();
        }

        public bool InputDownPressed()
        {
            return KeyboardHelper.InputDownPressed();
        }

        public bool InputMovePressed()
        {
            return Owner.IsMouseInPane() && MouseHelper.MouseMoved();
        }

        public bool InputConfirmPressed()
        {
            return KeyboardHelper.InputConfirmPressed() || Owner.IsPaneClicked();
        }

        public bool InputConfirmPressed(float MinX, float MinY, float MaxX, float MaxY)
        {
            return KeyboardHelper.InputConfirmPressed() || (IsInZone(MinX, MinY, MaxX, MaxY) && MouseHelper.InputLeftButtonPressed());
        }

        public bool InputCancelPressed()
        {
            return KeyboardHelper.InputCancelPressed() || (Owner.IsMouseInPane() && MouseHelper.InputRightButtonPressed());
        }

        public bool InputCommand1Pressed()
        {
            return KeyboardHelper.InputCommand1Pressed();
        }

        public bool InputCommand2Pressed()
        {
            return KeyboardHelper.InputCommand2Pressed();
        }

        public bool InputLButtonPressed()
        {
            return InputHelper.InputLButtonPressed();
        }

        public bool InputRButtonPressed()
        {
            return InputHelper.InputRButtonPressed();
        }

        public bool InputSkipPressed()
        {
            return KeyboardHelper.InputSkipPressed();
        }

        public bool InputLeftHold()
        {
            return InputHelper.InputLeftHold();
        }

        public bool InputRightHold()
        {
            return InputHelper.InputRightHold();
        }

        public bool InputUpHold()
        {
            return InputHelper.InputUpHold();
        }

        public bool InputDownHold()
        {
            return InputHelper.InputDownHold();
        }

        public bool IsInZone(float MinX, float MinY, float MaxX, float MaxY)
        {
            int PaneX = MouseHelper.MouseStateCurrent.X - Owner.Pane.X;
            int PaneY = MouseHelper.MouseStateCurrent.Y - Owner.Pane.Y;
            return Owner.IsMouseInPane() && PaneX >= MinX && PaneX <= MaxX && PaneY >= MinY && PaneY <= MaxY;
        }
    }
}
