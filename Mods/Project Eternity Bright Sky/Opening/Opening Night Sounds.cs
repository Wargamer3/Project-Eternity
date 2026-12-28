using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sounds of the Dark Genie's coming (SndInfo in game/title/op_c.cpp): the cut's effects are not in the script but in this table, each at a
    /// tick of the count that starts with the genie's first camera.
    /// </summary>
    public static class OpeningNightSounds
    {
        private const int Program = 40;
        private const int CrashTick = 3006;
        private const int CrashProgram = 1;
        private const int CrashKey = 67;

        /// <summary>
        /// The key then its tick. The first beam on the village and its blast (61 and 64) come 21 ticks later on the disc, half a second after the
        /// blast is seen; here they fall with it, as those of the other beams do.
        /// </summary>
        private static readonly Point[] ArraySound =
        {
            new Point(50, 893), new Point(55, 1100), new Point(52, 1100), new Point(52, 1292), new Point(56, 1292), new Point(57, 1292), new Point(52, 1554),
            new Point(57, 1554), new Point(53, 1585), new Point(55, 1585), new Point(52, 1863), new Point(57, 1863), new Point(52, 2033), new Point(57, 2033),
            new Point(52, 2115), new Point(57, 2115), new Point(53, 2156), new Point(55, 2156), new Point(53, 2217), new Point(57, 2217), new Point(53, 2275),
            new Point(55, 2275), new Point(59, 2349), new Point(71, 2441), new Point(61, 2424), new Point(62, 2469), new Point(64, 2482), new Point(65, 2528),
            new Point(62, 2528), new Point(66, 2586), new Point(61, 2588), new Point(67, 2642), new Point(61, 2686), new Point(69, 2740), new Point(62, 2756),
            new Point(69, 2810), new Point(72, 3006), new Point(67, 3307), new Point(74, 3339), new Point(74, 3572), new Point(75, 4255), new Point(77, 4305)
        };

        public static void Play(int Tick, OpeningSounds Sounds)
        {
            foreach (Point ActiveSound in ArraySound)
            {
                if (ActiveSound.Y == Tick)
                {
                    Sounds.Play(OpeningSounds.Ports.Effect, Program, ActiveSound.X, 1f);
                }
            }

            if (Tick == CrashTick)
            {
                Sounds.Play(OpeningSounds.Ports.Effect, CrashProgram, CrashKey, 1f);
            }
        }
    }
}
