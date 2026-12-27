using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;
using Buttons = Microsoft.Xna.Framework.Input.Buttons;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Shows the button a scene asks for as the player has it: that of the gamepad, or the key of the keyboard, whichever was used last.
    /// </summary>
    public sealed class PlayerPromptDisplay : ScenePromptDisplay
    {
        private readonly PlayerOverseer Owner;
        private bool ShowsPad;

        public PlayerPromptDisplay(GraphicsDevice Device, ContentManager Content, PlayerOverseer Owner)
            : base(Device, Content)
        {
            this.Owner = Owner;
        }

        public override void Draw(CustomSpriteBatch g, Rectangle Canvas, CinematicPlayback Playback)
        {
            ControllerHelper Pad = Owner.GetEditorPad();
            if (!Owner.OwnsKeyboard || (Pad != null && WorldEditorController.IsUsing(Pad)))
            {
                ShowsPad = true;
            }
            else if (KeyboardHelper.PlayerState.GetPressedKeyCount() > 0)
            {
                ShowsPad = false;
            }

            base.Draw(g, Canvas, Playback);
        }

        protected override string GetButtonText(SceneButtonPrompt.Buttons Button)
        {
            if (!ShowsPad)
            {
                return base.GetButtonText(Button);
            }

            switch (Button)
            {
                case SceneButtonPrompt.Buttons.Confirm:
                    return EditorShortcuts.GetButtonName(GamepadInput.ConfirmButton);

                case SceneButtonPrompt.Buttons.Cancel:
                    return EditorShortcuts.GetButtonName(GamepadInput.CancelButton);

                case SceneButtonPrompt.Buttons.LButton:
                    return EditorShortcuts.GetButtonName(GamepadInput.LButton);

                case SceneButtonPrompt.Buttons.RButton:
                    return EditorShortcuts.GetButtonName(GamepadInput.RButton);

                default:
                    // The directions have the names of the arrows.
                    return Button.ToString();
            }
        }
    }
}
