using System.Threading.Tasks;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class LobbyKeyboard
    {
        private readonly string Title;
        private readonly string Description;

        private string DefaultText;
        private bool IsWaitingToOpen;
        private Task<string> TypedText;

        public LobbyKeyboard(string Title, string Description)
        {
            this.Title = Title;
            this.Description = Description;
        }

        public void Open(string DefaultText)
        {
            this.DefaultText = DefaultText;
            TypedText = null;
            IsWaitingToOpen = true;
        }

        public void Update()
        {
            if (IsWaitingToOpen)
            {
                IsWaitingToOpen = false;
                TypedText = KeyboardInput.Show(Title, Description, DefaultText);
            }
        }

        public bool IsClosed()
        {
            return TypedText != null && TypedText.IsCompleted;
        }

        public bool WasCancelled()
        {
            return TypedText.Result == null;
        }

        public string GetText()
        {
            return TypedText.Result.Trim();
        }
    }
}
