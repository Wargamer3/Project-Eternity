using System;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lines someone picks from when they answer, written in the editors with a | between them.
    public static class SpokenLines
    {
        private const double ShownSeconds = 3d;

        public static void Say(PlayerCharacter Speaker, string Lines)
        {
            string[] ArrayLine = Lines.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (ArrayLine.Length > 0)
            {
                SpeechBubbles.Say(Speaker, ArrayLine[RandomHelper.Next(ArrayLine.Length)], ShownSeconds);
            }
        }
    }
}
