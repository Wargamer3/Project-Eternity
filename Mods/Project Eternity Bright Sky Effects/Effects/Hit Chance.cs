using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The chance of what a hit can do: a blow of several hits shares it between them, one in a hundred at least.
    /// </summary>
    public static class HitChance
    {
        public static int Share(int Chance, ActionCollisionPrimitive Hit)
        {
            return Math.Max(1, Chance / Math.Max(1, Hit.Hit.HitCount));
        }
    }
}
