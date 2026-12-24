using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The damage dice several Strikes roll only once, as one wide swing at two creatures: each Strike reads the dice in the same order, and those an earlier one already
    /// rolled show the same face. A Strike that rolls more of them, as against a creature that bleeds, rolls the others itself.
    /// </summary>
    public sealed class SharedDamageDice
    {
        private readonly Dictionary<int, List<int>> DicRolledFaceByDieFaces;
        // How many dice of each number of faces the current Strike read.
        private readonly Dictionary<int, int> DicReadCountByDieFaces;

        public SharedDamageDice()
        {
            DicRolledFaceByDieFaces = new Dictionary<int, List<int>>();
            DicReadCountByDieFaces = new Dictionary<int, int>();
        }

        // The next Strike reads the dice from the first one.
        public void StartStrike()
        {
            DicReadCountByDieFaces.Clear();
        }

        public int Roll(int DieFaces)
        {
            List<int> ListRolledFace;
            if (!DicRolledFaceByDieFaces.TryGetValue(DieFaces, out ListRolledFace))
            {
                ListRolledFace = new List<int>();
                DicRolledFaceByDieFaces.Add(DieFaces, ListRolledFace);
            }

            int ReadCount;
            DicReadCountByDieFaces.TryGetValue(DieFaces, out ReadCount);
            DicReadCountByDieFaces[DieFaces] = ReadCount + 1;
            if (ReadCount == ListRolledFace.Count)
            {
                ListRolledFace.Add(RandomHelper.Next(DieFaces) + 1);
            }

            return ListRolledFace[ReadCount];
        }
    }
}
