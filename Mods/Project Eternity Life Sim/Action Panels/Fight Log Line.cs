using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A line of the fight log viewer, already wrapped to the screen width, in runs of color. A separator between rounds is drawn as a rule
    // instead of text.
    public sealed class FightLogLine
    {
        public readonly List<FightLogSegment> ListSegment;
        public readonly bool IsRoundSeparator;

        public FightLogLine(string Text, Color TextColor, bool IsRoundSeparator)
        {
            ListSegment = new List<FightLogSegment>();
            ListSegment.Add(new FightLogSegment(Text, TextColor));
            this.IsRoundSeparator = IsRoundSeparator;
        }

        public FightLogLine(List<FightLogSegment> ListSegment)
        {
            this.ListSegment = ListSegment;
            IsRoundSeparator = false;
        }
    }
}
