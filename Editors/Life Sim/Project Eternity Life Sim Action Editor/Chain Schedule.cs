using System.Collections.Generic;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    // A chain of blows from the first to the last, as fast as a character makes it in an action fight when it keeps on attacking.
    public sealed class ChainSchedule
    {
        public readonly List<ScheduledBlow> ListBlow;

        public ChainSchedule()
        {
            ListBlow = new List<ScheduledBlow>();
        }

        public double GetLength()
        {
            if (ListBlow.Count == 0)
            {
                return 0d;
            }

            return ListBlow[ListBlow.Count - 1].LastSecond;
        }

        public void Add(ChainedBlow Blow, GestureMotion Motion, float Speed, bool IsLast)
        {
            ListBlow.Add(new ScheduledBlow(Blow, Motion, Speed, GetLength(), IsLast));
        }

        // The place in the chain of the blow made at that second.
        public int GetIndexAt(double ChainSecond)
        {
            for (int B = 0; B < ListBlow.Count; B++)
            {
                if (ChainSecond < ListBlow[B].LastSecond)
                {
                    return B;
                }
            }

            return ListBlow.Count - 1;
        }
    }
}
