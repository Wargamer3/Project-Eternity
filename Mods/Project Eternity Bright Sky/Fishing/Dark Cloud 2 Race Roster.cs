using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The fish of the title's Free Race (CGyoRaceData): 64 places kept with the extras, and the six of them that swim in the next race with the tank each was
    /// made ready in.
    /// </summary>
    public class DarkCloud2RaceRoster
    {
        public const int FishCount = 64;
        public const int EntrantCount = 6;
        public const int NoFish = -1;
        public const int NoTactics = -1;

        public readonly PartyBagSlot[] ArrayFish;

        /// <summary>
        /// The number of each fish that swims, or NoFish, and its tactics.
        /// </summary>
        public readonly int[] ArrayEntrant;
        public readonly int[] ArrayTactics;

        public DarkCloud2RaceRoster()
        {
            ArrayFish = new PartyBagSlot[FishCount];
            for (int F = 0; F < FishCount; ++F)
            {
                ArrayFish[F] = new PartyBagSlot();
            }

            ArrayEntrant = new int[EntrantCount];
            ArrayTactics = new int[EntrantCount];
            ClearEntrants();
        }

        public void Save(BinaryWriter BW)
        {
            foreach (PartyBagSlot ActiveFish in ArrayFish)
            {
                ActiveFish.Save(BW);
            }
        }

        public void Load(BinaryReader BR)
        {
            foreach (PartyBagSlot ActiveFish in ArrayFish)
            {
                ActiveFish.Load(BR);
            }
        }

        public void ClearEntrants()
        {
            for (int E = 0; E < EntrantCount; ++E)
            {
                ArrayEntrant[E] = NoFish;
                ArrayTactics[E] = NoTactics;
            }
        }

        /// <summary>
        /// The first place without a fish, or NoFish.
        /// </summary>
        public int GetEmptyPlace()
        {
            for (int F = 0; F < FishCount; ++F)
            {
                if (ArrayFish[F].IsEmpty)
                {
                    return F;
                }
            }

            return NoFish;
        }

        /// <summary>
        /// The place in the race of a fish, or NoFish; NoFish itself gives the first place without a fish.
        /// </summary>
        public int GetEntrantOf(int FishNumber)
        {
            for (int E = 0; E < EntrantCount; ++E)
            {
                if (ArrayEntrant[E] == FishNumber)
                {
                    return E;
                }
            }

            return NoFish;
        }

        /// <summary>
        /// The fish at a place of the race, null when there is none.
        /// </summary>
        public PartyBagSlot GetEntrant(int Entrant)
        {
            if (ArrayEntrant[Entrant] == NoFish)
            {
                return null;
            }

            return ArrayFish[ArrayEntrant[Entrant]];
        }

        public bool HasEntrant()
        {
            for (int E = 0; E < EntrantCount; ++E)
            {
                if (ArrayEntrant[E] != NoFish)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
