using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Units;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class BoxPlace
    {
        public static void SizeOf(BoxKind Kind, float Tile, bool Upright, out float Width, out float Height, out float Length)
        {
            if (Tile <= 0f)
            {
                Tile = 32f;
            }

            Width = Tile;
            Height = Tile;
            Length = Tile;
            if (Kind == BoxKind.Step)
            {
                Height = Tile * 0.5f;
            }
            else if (Kind == BoxKind.Long && Upright)
            {
                Height = Tile * 3f;
            }
            else if (Kind == BoxKind.Long)
            {
                Length = Tile * 3f;
            }
        }

        public static FurnitureItem Place(IList<FurnitureItem> Boxes, Vector3 Cursor, float Tile, BoxKind Kind, string Interaction, bool Upright)
        {
            float Width;
            float Height;
            float Length;
            SizeOf(Kind, Tile, Upright, out Width, out Height, out Length);

            float Base;
            if (Cursor.Z > 0f)
            {
                Base = Cursor.Z;
            }
            else
            {
                Base = 0f;
            }
            if (Boxes != null)
            {
                for (int B = 0; B < Boxes.Count; B++)
                {
                    FurnitureItem Under = Boxes[B];
                    float DX = System.Math.Abs(Cursor.X - Under.Position.X);
                    float DY = System.Math.Abs(Cursor.Y - Under.Position.Y);
                    if (DX <= (Width + Under.Width) * 0.5f && DY <= (Length + Under.Length) * 0.5f)
                    {
                        float Top = Under.Position.Z + Under.Height;
                        if (Top > Base)
                        {
                            Base = Top;
                        }
                    }
                }
            }

            FurnitureItem Box = new FurnitureItem();
            Box.Kind = Kind;
            Box.Width = Width;
            Box.Height = Height;
            Box.Length = Length;
            Box.Upright = Upright;
            Box.Interaction = Interaction;
            Box.Floor = BuildFloor.Index(Base);
            Box.Position = new Vector3(Cursor.X, Cursor.Y, Base);

            return Box;
        }

        public static FurnitureItem Under(IList<FurnitureItem> Boxes, Vector3 Cursor)
        {
            FurnitureItem Found = null;
            float Best = 0f;
            if (Boxes == null)
            {
                return null;
            }

            for (int B = 0; B < Boxes.Count; B++)
            {
                FurnitureItem Box = Boxes[B];
                if (!Box.Contains(new Vector3(Cursor.X, Cursor.Y, Box.Position.Z + 1f)) && System.Math.Abs(Cursor.X - Box.Position.X) > Box.Width
                    && System.Math.Abs(Cursor.Y - Box.Position.Y) > Box.Length)
                {
                    continue;
                }

                if (System.Math.Abs(Cursor.X - Box.Position.X) > Box.Width * 0.5f + 8f || System.Math.Abs(Cursor.Y - Box.Position.Y) > Box.Length * 0.5f + 8f)
                {
                    continue;
                }

                if (Found == null || Box.Position.Z >= Best)
                {
                    Found = Box;
                    Best = Box.Position.Z;
                }
            }

            return Found;
        }

        public static void PlaceWall(LifeSimMap Map, int X, int Y)
        {
            if (Map == null || Map.LayerManager == null || Map.LayerManager.ListLayer.Count == 0)
            {
                return;
            }

            if (X < 0 || Y < 0 || X >= Map.MapSize.X || Y >= Map.MapSize.Y)
            {
                return;
            }

            Map.LayerManager.ListLayer[0].ArrayTerrain[X, Y].TerrainTypeIndex = UnitStats.TerrainWallIndex;
        }

        public static void ClearWall(LifeSimMap Map, int X, int Y)
        {
            if (Map == null || Map.LayerManager == null || Map.LayerManager.ListLayer.Count == 0)
            {
                return;
            }

            if (X < 0 || Y < 0 || X >= Map.MapSize.X || Y >= Map.MapSize.Y)
            {
                return;
            }

            Map.LayerManager.ListLayer[0].ArrayTerrain[X, Y].TerrainTypeIndex = UnitStats.TerrainLandIndex;
        }

        public static void Cell(Vector3 Ground, float Tile, out int X, out int Y)
        {
            if (Tile <= 0f)
            {
                Tile = 32f;
            }

            X = (int)System.Math.Floor(Ground.X / Tile);
            Y = (int)System.Math.Floor(Ground.Y / Tile);
        }

        public static BuildingItem Wall(float Tile, int X, int Y)
        {
            if (Tile <= 0f)
            {
                Tile = 32f;
            }

            float Width;
            float Height;
            float Length;
            SizeOf(BoxKind.Long, Tile, true, out Width, out Height, out Length);
            BuildingItem Box = new BuildingItem();
            Box.Kind = BuildingKind.Wall;
            Box.Width = Width;
            Box.Height = Height;
            Box.Length = Length;
            Box.Floor = 0;
            Box.Position = new Vector3((X + 0.5f) * Tile, (Y + 0.5f) * Tile, 0f);
            return Box;
        }

        public static void Keep(MapInfo Here, FurnitureItem Box)
        {
            if (Here == null || Box == null)
            {
                return;
            }

            Vector3 ChunkPosition = InChunk(Here, Box);
            MapInfo.PieceSelection Selection = Here.SelectPieces(ChunkPosition);
            if (Selection.Structure == null)
            {
                Box.Position = ChunkPosition;
            }
            else
            {
                Box.Position = Selection.Point;
            }
            Keep(Selection, Box);
        }

        public static void Keep(MapInfo.PieceSelection Selection, FurnitureItem Box)
        {
            if (Selection == null || Box == null)
            {
                return;
            }

            if (Selection.Structure != null)
            {
                if (Selection.Chunk != null && Selection.Chunk.LooseFurniture.Remove(Box))
                {
                    WorldStream.QueueChunkSave(Selection.Chunk);
                }

                Selection.Structure.World.Add(Selection.Structure, Box);
            }
            else
            {
                if (Box.Structure != null)
                {
                    Box.Structure.World.Remove(Box);
                }

                if (!Selection.Furniture.Contains(Box))
                {
                    Selection.Furniture.Add(Box);
                }
                WorldStream.QueueChunkSave(Selection.Chunk);
            }

            BuildingZones.Refresh(Selection.Chunk);
        }

        public static void Keep(MapInfo Here, BuildingItem Box)
        {
            if (Here == null || Box == null)
            {
                return;
            }

            Vector3 ChunkPosition = InChunk(Here, Box);
            MapInfo.PieceSelection Selection = Here.SelectPieces(ChunkPosition);
            if (Selection.Structure == null)
            {
                Box.Position = ChunkPosition;
            }
            else
            {
                Box.Position = Selection.Point;
            }
            Keep(Selection, Box);
        }

        static Vector3 InChunk(MapInfo Here, PlacedPiece Box)
        {
            if (Box.Structure == null)
            {
                return Box.Position;
            }

            double OffsetX;
            if (Here.MapMapContainer == null)
            {
                OffsetX = 0d;
            }
            else
            {
                OffsetX = Here.MapMapContainer.OffsetX;
            }
            double OffsetY;
            if (Here.MapMapContainer == null)
            {
                OffsetY = 0d;
            }
            else
            {
                OffsetY = Here.MapMapContainer.OffsetY;
            }
            return new Vector3((float)(Box.Structure.OriginX + Box.Position.X - OffsetX), (float)(Box.Structure.OriginY + Box.Position.Y - OffsetY), Box.Position.Z);
        }

        public static void Keep(MapInfo.PieceSelection Selection, BuildingItem Box)
        {
            if (Selection == null || Box == null)
            {
                return;
            }

            if (Selection.Structure != null)
            {
                if (Selection.Chunk != null && Selection.Chunk.LooseBuildings.Remove(Box))
                {
                    WorldStream.QueueChunkSave(Selection.Chunk);
                }

                Selection.Structure.World.Add(Selection.Structure, Box);
            }
            else
            {
                if (Box.Structure != null)
                {
                    Box.Structure.World.Remove(Box);
                }

                if (!Selection.Buildings.Contains(Box))
                {
                    Selection.Buildings.Add(Box);
                }
                WorldStream.QueueChunkSave(Selection.Chunk);
            }

            BuildingZones.Refresh(Selection.Chunk);
        }

        public static void Drop(MapInfo Here, FurnitureItem Box)
        {
            if (Box == null)
            {
                return;
            }

            IList<FurnitureItem> Furniture = null;
            if (Box.Structure != null)
            {
                Furniture = Box.Structure.Furniture;
            }
            else if (Here != null)
            {
                Furniture = Here.LooseFurniture;
            }
            FurnitureItem Note = NoticeboardNotes.Attached(Box, Furniture);
            while (Note != null)
            {
                Drop(Here, Note);
                Note = NoticeboardNotes.Attached(Box, Furniture);
            }
            FurnitureItem Hanging = HangingChains.UnsupportedAfterRemoving(Box, Furniture);
            while (Hanging != null)
            {
                Drop(Here, Hanging);
                Hanging = HangingChains.UnsupportedAfterRemoving(Box, Furniture);
            }

            if (Box.Structure != null)
            {
                if (Here != null && Here.MapMapContainer != null)
                {
                    Box.Position = InChunk(Here, Box);
                }

                Box.Structure.World.Remove(Box);
            }
            else if (Here != null && Here.LooseFurniture.Remove(Box))
            {
                WorldStream.QueueChunkSave(Here);
            }

            BuildingZones.Refresh(Here);
        }

        public static void Drop(MapInfo Here, BuildingItem Box)
        {
            if (Box == null)
            {
                return;
            }

            IList<FurnitureItem> Furniture = null;
            if (Box.Structure != null)
            {
                Furniture = Box.Structure.Furniture;
            }
            else if (Here != null)
            {
                Furniture = Here.LooseFurniture;
            }

            if (Furniture != null && (Box.Kind == BuildingKind.OverheadBeam || Box.Kind == BuildingKind.Floor))
            {
                IList<BuildingItem> Buildings;
                if (Box.Structure != null)
                {
                    Buildings = Box.Structure.Buildings;
                }
                else
                {
                    Buildings = Here.LooseBuildings;
                }

                FurnitureItem Hanging = HangingChains.UnsupportedAfterRemoving(Box, Furniture, Buildings);
                while (Hanging != null)
                {
                    Drop(Here, Hanging);
                    Hanging = HangingChains.UnsupportedAfterRemoving(Box, Furniture, Buildings);
                }
            }

            if (Furniture != null && WallPlan.IsBarBeam(Box))
            {
                IList<BuildingItem> Buildings;
                if (Box.Structure != null)
                {
                    Buildings = Box.Structure.Buildings;
                }
                else
                {
                    Buildings = Here.LooseBuildings;
                }

                for (int F = Furniture.Count - 1; F >= 0; F--)
                {
                    FurnitureItem Corner = Furniture[F];
                    if (!BuildPlan.BeamCornerOn(Corner, Box))
                    {
                        continue;
                    }

                    bool Supported = false;
                    foreach (BuildingItem Beam in Buildings)
                    {
                        if (Beam != Box && WallPlan.IsBarBeam(Beam) && BuildPlan.BeamCornerOn(Corner, Beam))
                        {
                            Supported = true;
                            break;
                        }
                    }
                    if (!Supported)
                    {
                        Drop(Here, Corner);
                    }
                }
            }

            if (Box.Kind == BuildingKind.Door && Furniture != null)
            {
                for (int F = Furniture.Count - 1; F >= 0; F--)
                {
                    FurnitureItem Leaf = Furniture[F];
                    if (BuiltDoor.BelongsToFrame(Leaf, Box))
                    {
                        Drop(Here, Leaf);
                    }
                }
            }

            if (Box.Structure != null)
            {
                if (Here != null && Here.MapMapContainer != null)
                {
                    Box.Position = InChunk(Here, Box);
                }

                Box.Structure.World.Remove(Box);
            }
            else if (Here != null && Here.LooseBuildings.Remove(Box))
            {
                WorldStream.QueueChunkSave(Here);
            }

            BuildingZones.Refresh(Here);
        }
    }

    public static class CursorGround
    {
        public static Vector3 From(Vector3 Cursor)
        {
            return new Vector3(Cursor.X, Cursor.Z, Cursor.Y);
        }
    }

}
