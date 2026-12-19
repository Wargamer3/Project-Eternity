using System.IO;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class CharacterQuote
    {
        public string Text;
        public string PortraitPath;
        public string VoicePath;
        public string AnimationPath;

        public CharacterQuote(string Text)
        {
            this.Text = Text;
            PortraitPath = string.Empty;
            VoicePath = string.Empty;
            AnimationPath = string.Empty;
        }

        public CharacterQuote(BinaryReader BR)
        {
            Text = BR.ReadString();
            PortraitPath = BR.ReadString();
            VoicePath = BR.ReadString();
            AnimationPath = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Text);
            BW.Write(PortraitPath);
            BW.Write(VoicePath);
            BW.Write(AnimationPath);
        }
    }
}
