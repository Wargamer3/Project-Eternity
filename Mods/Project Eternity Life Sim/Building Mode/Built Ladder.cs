using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class BuiltLadder
    {
        public const string Name = "Hearthvale Wooden Ladder";
        const float EdgeClearance = PhysicsManager.CharacterRadius + 4f;
        const float FootClearance = .35f;

        internal static string Place(FurnitureItem Ladder, CatalogItem Card, Vector3 Cursor, float Tile, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings,
            MapInfo.PieceSelection Selection)
        {
            if (Buildings == null)
            {
                return "Needs a landing edge";
            }

            float Best = Tile * Tile * .25f;
            bool Found = false;
            foreach (BuildingItem Landing in Buildings)
            {
                if (Landing.Kind != BuildingKind.Floor || Landing.Floor < Ladder.Floor || Landing.Floor > Ladder.Floor + 1)
                {
                    continue;
                }

                for (int E = 0; E < 4; E++)
                {
                    float Angle = Landing.Angle + E * MathHelper.PiOver2;
                    Vector3 Across = Forward(Angle);
                    Vector3 Along = new Vector3(Across.Y, -Across.X, 0f);
                    float Width = Landing.Width;
                    float Depth = Landing.Length;
                    if (E % 2 != 0)
                    {
                        Width = Landing.Length;
                        Depth = Landing.Width;
                    }
                    if (Width < 2f * EdgeClearance || Depth < 2f * EdgeClearance)
                    {
                        continue;
                    }

                    float Side = MathHelper.Clamp(Vector3.Dot(Cursor - Landing.Position, Along), -Width * .5f + EdgeClearance, Width * .5f - EdgeClearance);
                    Vector3 Edge = Landing.Position + Along * Side + Across * (Depth * .5f);
                    float Distance = Vector2.DistanceSquared(new Vector2(Cursor.X, Cursor.Y), new Vector2(Edge.X, Edge.Y));
                    if (Distance >= Best)
                    {
                        continue;
                    }

                    Vector3 Upper = Edge - Across * EdgeClearance;
                    Vector3 Lower = Edge + Across * EdgeClearance;
                    float Top = Landing.WalkHeightAt(Upper.X, Upper.Y);
                    Vector3 Terrain = Lower;
                    MapInfo Map = null;
                    if (Selection != null)
                    {
                        Map = Selection.Chunk;
                        Terrain = Selection.ToChunk(Lower);
                    }

                    float Bottom = SupportHeight(Buildings, Ladder.Floor, Lower, Map, Terrain);
                    float Rise = Top - Bottom;
                    float EdgeHeight = Landing.WalkHeightAt(Edge.X - Across.X * FootClearance, Edge.Y - Across.Y * FootClearance);
                    Lower.Z = Bottom;
                    if (!float.IsFinite(Rise) || Rise <= NavMeshLimits.AgentMaxClimb || Math.Abs(EdgeHeight - Top) > .5f
                        || !ClimbSideOpen(Buildings, Lower, Top))
                    {
                        continue;
                    }

                    float Scale = Rise / Card.ModelMeters;
                    Ladder.Width = Card.Span * Scale;
                    Ladder.Length = Card.Depth * Scale;
                    Ladder.Height = Rise;
                    Ladder.Position = new Vector3(Edge.X, Edge.Y, Bottom) + Across * (Ladder.Length * .5f);
                    Ladder.Angle = Angle;
                    Best = Distance;
                    Found = true;
                }
            }

            if (!Found)
            {
                return "Needs a landing edge";
            }
            if (BuildPlan.FurnitureBlocked(Ladder, Furniture, Buildings))
            {
                return "Something blocks the ladder";
            }

            return null;
        }

        static float SupportHeight(IList<BuildingItem> Buildings, int Floor, Vector3 Local, MapInfo Map, Vector3 Terrain)
        {
            float Height = float.NegativeInfinity;
            if (Floor == 0)
            {
                // The foot can stand on the ground of the next chunk.
                MapInfo FootMap = Map;
                Vector3 FootPoint = Terrain;
                if (ChunkCross.Outside(Map, Terrain.X, Terrain.Y))
                {
                    Vector2 WorldFoot = StructureWorld.OriginOf(Map) + new Vector2(Terrain.X, Terrain.Y);
                    MapInfo NextMap = ChunkCross.At(WorldFoot.X, WorldFoot.Y);
                    if (NextMap != null)
                    {
                        FootMap = NextMap;
                        FootPoint = ChunkOrigin.Rebase(Terrain, Map, NextMap);
                    }
                }

                Height = HeightField.View(FootMap, FootPoint.X, FootPoint.Y, 0);
            }
            foreach (BuildingItem FloorPiece in Buildings)
            {
                if (FloorPiece.Kind == BuildingKind.Floor && FloorPiece.Floor == Floor)
                {
                    Height = Math.Max(Height, FloorPiece.WalkHeightAt(Local.X, Local.Y));
                }
            }
            return Height;
        }

        static bool ClimbSideOpen(IList<BuildingItem> Buildings, Vector3 Lower, float Top)
        {
            foreach (BuildingItem Floor in Buildings)
            {
                if (Floor.Kind != BuildingKind.Floor)
                {
                    continue;
                }
                float Height = Floor.WalkHeightAt(Lower.X, Lower.Y);
                if (Height > Lower.Z + .5f && Height <= Top + .5f)
                {
                    return false;
                }
            }

            return true;
        }

        static Vector3 Forward(float Angle)
        {
            return new Vector3(-MathF.Sin(Angle), MathF.Cos(Angle), 0f);
        }

        public static NavOffMeshLink Link(FurnitureItem Ladder, IList<BuildingItem> Buildings, MapInfo Map, Vector3 Shift)
        {
            if (Ladder == null || Ladder.Interaction != Name)
            {
                return null;
            }

            Vector3 Facing = Forward(Ladder.Angle);
            Vector3 Edge = Ladder.Position - Facing * (Ladder.Length * .5f);
            Vector3 Lower = Edge + Facing * EdgeClearance;
            Vector3 Upper = Edge - Facing * EdgeClearance + Vector3.UnitZ * Ladder.Height;
            float StartHeight = SupportHeight(Buildings, Ladder.Floor, Lower, Map, Lower + Shift);
            if (Math.Abs(StartHeight - Lower.Z) > 1f || !ClimbSideOpen(Buildings, Lower, Upper.Z))
            {
                return null;
            }

            foreach (BuildingItem Landing in Buildings)
            {
                if (Landing.Kind == BuildingKind.Floor && Math.Abs(Landing.WalkHeightAt(Upper.X, Upper.Y) - Upper.Z) <= .5f)
                {
                    return new NavOffMeshLink(Traversal.Ladder, Lower + Shift + Vector3.UnitZ * FootClearance, Upper + Shift + Vector3.UnitZ * FootClearance);
                }
            }
            return null;
        }
    }
}
