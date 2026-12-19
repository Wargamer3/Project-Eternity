using System.Threading.Tasks;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Asks the editor's user for a name or a number: with the system keyboard prompt while the mouse and keyboard are in use, and with
    // the on-screen keyboard while the gamepad is, so text entry never needs a keyboard.
    public sealed class EditorTextPrompt
    {
        public readonly ScreenKeyboard Keyboard;
        // Set by the editor each frame from the device in use.
        public bool PadActive;

        public EditorTextPrompt()
        {
            Keyboard = new ScreenKeyboard();
        }

        public bool IsShowing()
        {
            return Keyboard.IsOpen() || KeyboardInput.IsVisible;
        }

        public Task<string> Show(string Title, string Description, string DefaultText)
        {
            if (PadActive)
            {
                return Keyboard.Show(Title, Description, DefaultText, false);
            }
            return KeyboardInput.Show(Title, Description, DefaultText);
        }

        public Task<string> ShowNumber(string Title, string Description, string DefaultText)
        {
            if (PadActive)
            {
                return Keyboard.Show(Title, Description, DefaultText, true);
            }
            return KeyboardInput.Show(Title, Description, DefaultText);
        }
    }
}
