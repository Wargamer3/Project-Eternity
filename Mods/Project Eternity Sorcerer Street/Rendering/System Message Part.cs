using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SystemMessagePart
    {
        public readonly Texture2D Icon;
        public readonly string Text;

        public SystemMessagePart(Texture2D Icon, string Text)
        {
            this.Icon = Icon;
            this.Text = Text;
        }
    }
}
