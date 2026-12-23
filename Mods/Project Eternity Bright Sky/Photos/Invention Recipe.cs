using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An invention (DATASET of inv6.lst): the item, the three ideas that lead to it, what it is made from, and how the menu shows its model.
    /// </summary>
    public class InventionRecipe
    {
        public const int IdeaCount = 3;

        /// <summary>
        /// The arguments that are not materials: the item, the ideas, one the game does not use, and the model's scale and place.
        /// </summary>
        private const int OtherArgumentCount = 9;

        public readonly int ItemNumber;
        public readonly int[] ArrayIdea;
        public readonly List<VillageMaterial> ListMaterial;
        public readonly float ModelScale;
        public readonly Vector3 ModelPosition;

        public InventionRecipe(GridMapStatement RecipeStatement)
        {
            ItemNumber = RecipeStatement.GetInteger(0);
            ArrayIdea = new int[IdeaCount];
            for (int I = 0; I < IdeaCount; ++I)
            {
                ArrayIdea[I] = RecipeStatement.GetInteger(I + 1);
            }

            ListMaterial = new List<VillageMaterial>();
            int MaterialCount = (RecipeStatement.ListArgument.Count - OtherArgumentCount) / 2;
            int Argument = IdeaCount + 1;
            for (int M = 0; M < MaterialCount; ++M)
            {
                ListMaterial.Add(new VillageMaterial(RecipeStatement.GetInteger(Argument), RecipeStatement.GetInteger(Argument + 1)));
                Argument += 2;
            }

            ++Argument;
            ModelScale = RecipeStatement.GetNumber(Argument);
            ModelPosition = new Vector3(RecipeStatement.GetNumber(Argument + 1), RecipeStatement.GetNumber(Argument + 2), RecipeStatement.GetNumber(Argument + 3));
        }

        /// <summary>
        /// How many of the invention's ideas are among those.
        /// </summary>
        public int CountIdeas(List<int> ListIdea)
        {
            int FoundCount = 0;
            foreach (int ActiveIdea in ArrayIdea)
            {
                if (ListIdea.Contains(ActiveIdea))
                {
                    ++FoundCount;
                }
            }

            return FoundCount;
        }

        /// <summary>
        /// How many times over the bag has the materials, up to MaximumCount.
        /// </summary>
        public int GetMakeCount(PartyBag Bag, int MaximumCount)
        {
            int MakeCount = MaximumCount;
            foreach (VillageMaterial ActiveMaterial in ListMaterial)
            {
                MakeCount = Math.Min(MakeCount, Bag.GetCount(ActiveMaterial.ItemNumber) / ActiveMaterial.Count);
            }

            return MakeCount;
        }
    }
}
