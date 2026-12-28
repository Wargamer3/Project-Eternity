using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Scene;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The buttons a scene asks for, read on the devices of the player who watches it.
    /// </summary>
    public sealed class PlayerSceneButtons : SceneButtonReader
    {
        private readonly PlayerOverseer Owner;

        public PlayerSceneButtons(PlayerOverseer Owner)
        {
            this.Owner = Owner;
        }

        protected override Vector2 GetStick()
        {
            ControllerHelper Pad = Owner.GetEditorPad();
            if (Pad == null)
            {
                return Vector2.Zero;
            }

            return Pad.LeftStickPosition();
        }

        protected override bool IsHeld(SceneButtonPrompt.Buttons Button)
        {
            PlayerInput Input = Owner.ActiveInputManager;
            switch (Button)
            {
                case SceneButtonPrompt.Buttons.Up:
                    // The game itself keeps the top of the d-pad for something else.
                    ControllerHelper Pad = Owner.GetEditorPad();
                    return Input.InputUpHold() || (Pad != null && Pad.IsButtonDown(Buttons.DPadUp));

                case SceneButtonPrompt.Buttons.Down:
                    return Input.InputDownHold();

                case SceneButtonPrompt.Buttons.Left:
                    return Input.InputLeftHold();

                case SceneButtonPrompt.Buttons.Right:
                    return Input.InputRightHold();

                case SceneButtonPrompt.Buttons.Cancel:
                    return Input.InputCancelHold();

                case SceneButtonPrompt.Buttons.LButton:
                    return Input.InputLButtonHold();

                case SceneButtonPrompt.Buttons.RButton:
                    return Input.InputRButtonHold();

                default:
                    return Input.InputConfirmHold();
            }
        }
    }
}
