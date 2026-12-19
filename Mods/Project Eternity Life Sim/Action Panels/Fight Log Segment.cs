using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A run of text in one color on a line of the logs screen.
    public sealed class FightLogSegment
    {
        public readonly string Text;
        public readonly Color TextColor;

        public FightLogSegment(string Text, Color TextColor)
        {
            this.Text = Text;
            this.TextColor = TextColor;
        }
    }
}
