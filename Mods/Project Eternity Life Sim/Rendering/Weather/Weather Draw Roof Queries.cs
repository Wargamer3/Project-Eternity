using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.LightningSystem;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static partial class WeatherDraw
    {
        public static bool CeilingAbove(float WorldX, float WorldZ, int Floor)
        {
            float Top;
            return LowestRoof(WorldX, WorldZ, Floor, out Top);
        }

        static bool UnderRoof(float WorldX, float WorldZ)
        {
            return CeilingAbove(WorldX, WorldZ, 0);
        }

        static float RoofHeight(float WorldX, float WorldZ)
        {
            float Top;
            if (LowestRoof(WorldX, WorldZ, 0, out Top))
            {
                return Top;
            }
            else
            {
                return -100000f;
            }
        }

        static bool RoofBetween(float WorldX, float WorldZ, float High, float Low, out float Top)
        {
            if (High < Low)
            {
                float Swap = High;
                High = Low;
                Low = Swap;
            }

            if (!LowestRoof(WorldX, WorldZ, 0, out Top))
            {
                return false;
            }

            return Top <= High + 0.4f && Top >= Low - 0.4f;
        }

        static bool LowestRoof(float WorldX, float WorldZ, int Floor, out float Top)
        {
            Top = 0f;
            bool Hit = false;
            IList<MapInfo> ListMaps = ChunkCross.Maps;
            if (ListMaps == null)
            {
                return false;
            }

            for (int M = 0; M < ListMaps.Count; M++)
            {
                MapInfo Chunk = ListMaps[M];
                if (Chunk == null || Chunk.MapMapContainer == null)
                {
                    continue;
                }

                float SpanX = Chunk.MapMapContainer.SpanX;
                float SpanY = Chunk.MapMapContainer.SpanY;
                if (SpanX <= 0f || SpanY <= 0f)
                {
                    continue;
                }

                float LocalX = WorldX - Chunk.MapMapContainer.OffsetX;
                float LocalY = WorldZ - Chunk.MapMapContainer.OffsetY;
                if (LocalX < 0f || LocalY < 0f || LocalX >= SpanX || LocalY >= SpanY)
                {
                    continue;
                }

                MapInfo.PieceSelection Selection = Chunk.SelectPieces(new Vector3(LocalX, LocalY, 0f));
                for (int B = 0; B < Selection.Buildings.Count; B++)
                {
                    BuildingItem Box = Selection.Buildings[B];
                    if (Box == null || Box.Kind != BuildingKind.Floor || Box.Floor <= Floor || !Box.FootprintContains(Selection.Point.X, Selection.Point.Y))
                    {
                        continue;
                    }

                    float Thick;
                    if (Box.Height > 0.5f)
                    {
                        Thick = Box.Height;
                    }
                    else
                    {
                        Thick = 4f;
                    }
                    if (Thick > 8f)
                    {
                        Thick = 8f;
                    }

                    float Slab = Box.Position.Z + Thick;
                    if (!Hit || Slab < Top)
                    {
                        Top = Slab;
                        Hit = true;
                    }
                }
            }

            return Hit;
        }

    }
}
