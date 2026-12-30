using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The trees of a chunk whose crowns reach over each square of its ground, in the order they are planted, so a place only looks at those over it.
    internal sealed class CrownIndex
    {
        private const float SquareSize = 256f;

        // How many trees and bushes the chunk had, to tell when others were planted.
        internal readonly int PlantCount;
        private static readonly List<ScatterSpot> ListNoCrown = new List<ScatterSpot>();
        private readonly Dictionary<long, List<ScatterSpot>> DicCrownBySquare;

        internal CrownIndex(List<ScatterSpot> ListPlant)
        {
            PlantCount = ListPlant.Count;
            DicCrownBySquare = new Dictionary<long, List<ScatterSpot>>();
            foreach (ScatterSpot Plant in ListPlant)
            {
                float Radius = ForestScatter.CrownRadius(Plant);
                if (Radius <= 0f)
                {
                    continue;
                }

                int LastX = GetSquare(Plant.Position.X + Radius);
                int LastZ = GetSquare(Plant.Position.Y + Radius);
                for (int Z = GetSquare(Plant.Position.Y - Radius); Z <= LastZ; Z++)
                {
                    for (int X = GetSquare(Plant.Position.X - Radius); X <= LastX; X++)
                    {
                        long Key = WorldStream.Key(X, Z);
                        if (!DicCrownBySquare.TryGetValue(Key, out List<ScatterSpot> ListCrown))
                        {
                            ListCrown = new List<ScatterSpot>();
                            DicCrownBySquare.Add(Key, ListCrown);
                        }

                        ListCrown.Add(Plant);
                    }
                }
            }
        }

        private static int GetSquare(float Place)
        {
            return Convert.ToInt32(MathF.Floor(Place / SquareSize));
        }

        // The place is in the frame of the chunk.
        internal List<ScatterSpot> GetCrownsOver(float LocalX, float LocalZ)
        {
            if (DicCrownBySquare.TryGetValue(WorldStream.Key(GetSquare(LocalX), GetSquare(LocalZ)), out List<ScatterSpot> ListCrown))
            {
                return ListCrown;
            }

            return ListNoCrown;
        }
    }
}
