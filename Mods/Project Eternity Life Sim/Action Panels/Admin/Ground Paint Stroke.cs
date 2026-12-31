using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One stroke of the Ground brush, over the chunks it touches. Undo and redo swap the paint of the chunks back and forth.
    internal sealed class GroundPaintStroke : WorldEdit
    {
        // How little a stamp changes how much of a cell is painted before the cell is left blank, as an eraser never takes all of it away.
        private const float LeastCover = 0.02f;

        private readonly WorldSlot Slot;
        private readonly GroundBrushSettings Settings;
        private readonly TerrainBrushStamp BrushStamp;
        // The paint each chunk had before the last switch. Null for a chunk without any.
        private readonly Dictionary<Point, GroundPaint> DicWaitingByCell;
        // The height the masks compare the ground to: the sampled one, or else that of the ground where the stroke started.
        private float Level;
        private bool Started;

        public GroundPaintStroke(GroundBrushSettings Settings, TerrainBrushStamp BrushStamp)
            : base("Ground")
        {
            this.Settings = new GroundBrushSettings(Settings);
            this.BrushStamp = BrushStamp;
            Slot = WorldStream.Slot;
            DicWaitingByCell = new Dictionary<Point, GroundPaint>();
            if (Slot != null && Settings.Paint == GroundBrushSettings.Paints.Layer)
            {
                Slot.Meadows.AskLayer(Settings.GetLayer());
            }
        }

        // Center is a place of the world, in units, and Height that of its ground.
        public bool Stamp(Vector2 Center, float Height, float Radius, float Strength)
        {
            if (Slot == null || Slot != WorldStream.Slot)
            {
                return false;
            }

            if (!Started)
            {
                Started = true;
                Level = Height;
                if (BrushStamp.HasSampledLevel)
                {
                    Level = BrushStamp.SampledLevel;
                }
            }

            BrushStamp.GatherLots(Center.X, Center.Y, Radius);
            int FirstX = Convert.ToInt32(MathF.Floor((Center.X - Radius) / Slot.ChunkSize));
            int LastX = Convert.ToInt32(MathF.Floor((Center.X + Radius) / Slot.ChunkSize));
            int FirstZ = Convert.ToInt32(MathF.Floor((Center.Y - Radius) / Slot.ChunkSize));
            int LastZ = Convert.ToInt32(MathF.Floor((Center.Y + Radius) / Slot.ChunkSize));
            bool Painted = false;
            for (int Z = FirstZ; Z <= LastZ; Z++)
            {
                for (int X = FirstX; X <= LastX; X++)
                {
                    if (!Slot.Holds(X, Z))
                    {
                        continue;
                    }

                    MapInfo Chunk = WorldStream.ChunkAt(X, Z, true);
                    if (Chunk.Heights != null && Chunk.Kind == GroundKind.Heightmap)
                    {
                        StampChunk(Chunk, Center - new Vector2(X, Z) * Slot.ChunkSize, Radius, Strength);
                        Painted = true;
                    }
                }
            }

            if (Painted)
            {
                MeadowGround.RefreshNear(Center, Radius);
            }

            return Painted;
        }

        // Without a window, as in a tool, nothing is drawn.
        private static void HoldNearPaint(Point Cell, GroundPaint Paint)
        {
            if (GameScreen.GraphicsDevice != null)
            {
                MeadowGround.HoldNearPaint(GameScreen.GraphicsDevice, Cell, Paint);
            }
        }

        private void StampChunk(MapInfo Chunk, Vector2 Center, float Radius, float Strength)
        {
            Point Cell = new Point(Chunk.ChunkX, Chunk.ChunkZ);
            if (!DicWaitingByCell.ContainsKey(Cell))
            {
                DicWaitingByCell.Add(Cell, Chunk.Paint);
                if (Chunk.Paint == null)
                {
                    Chunk.Paint = new GroundPaint(Slot.ChunkSize);
                }
                else
                {
                    Chunk.Paint = new GroundPaint(Chunk.Paint);
                }

                HoldNearPaint(Cell, Chunk.Paint);
            }

            WorldGrounds Grounds = Slot.Grounds;
            Vector2 Corner = new Vector2(Chunk.ChunkX, Chunk.ChunkZ) * Slot.ChunkSize;
            List<MeadowZone> ListNearZone = Slot.Meadows.GetZonesIn(Corner + Center - new Vector2(Radius), Corner + Center + new Vector2(Radius));
            int LastCell = Chunk.Paint.CellsAcross - 1;
            int FirstColumn = Math.Max(0, Convert.ToInt32(MathF.Floor((Center.X - Radius) / GroundPaint.CellSize)));
            int LastColumn = Math.Min(LastCell, Convert.ToInt32(MathF.Floor((Center.X + Radius) / GroundPaint.CellSize)));
            int FirstRow = Math.Max(0, Convert.ToInt32(MathF.Floor((Center.Y - Radius) / GroundPaint.CellSize)));
            int LastRow = Math.Min(LastCell, Convert.ToInt32(MathF.Floor((Center.Y + Radius) / GroundPaint.CellSize)));
            for (int R = FirstRow; R <= LastRow; R++)
            {
                for (int C = FirstColumn; C <= LastColumn; C++)
                {
                    Vector2 Place = new Vector2(C + 0.5f, R + 0.5f) * GroundPaint.CellSize;
                    float Distance = Vector2.Distance(Place, Center);
                    if (Distance > Radius)
                    {
                        continue;
                    }

                    float Height;
                    Chunk.Heights.Sample(Place.X, Place.Y, out Height, out _, out _);
                    if (BrushStamp.IsMasked(Height, Corner.X + Place.X, Corner.Y + Place.Y, Level))
                    {
                        continue;
                    }

                    StampCell(Chunk.Paint, C, R, WorldMeadows.GetLook(ListNearZone, Corner + Place), BrushStamp.GetWeight(Distance, Radius) * Strength, Grounds);
                }
            }
        }

        // A cell the brush paints for the first time starts with the look of its region.
        private void StampCell(GroundPaint Paint, int Column, int Row, MeadowLook RegionLook, float Weight, WorldGrounds Grounds)
        {
            float Cover = Paint.GetCover(Column, Row);
            if (Settings.Paint == GroundBrushSettings.Paints.Erase)
            {
                Cover *= 1f - Weight;
                if (Cover < LeastCover)
                {
                    Cover = 0f;
                }

                Paint.SetCell(Column, Row, Paint.GetLook(Column, Row), Cover);
                return;
            }

            MeadowLook Look = RegionLook;
            if (Cover > 0f)
            {
                Look = MeadowLook.Blend(RegionLook, Paint.GetLook(Column, Row), Cover);
            }

            Paint.SetCell(Column, Row, Settings.GetPainted(Look, Weight, Grounds), 1f);
        }

        // Once the stroke ends: what is made from the paint follows it.
        public void Settle()
        {
            foreach (Point Cell in DicWaitingByCell.Keys)
            {
                MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
                if (Chunk.Paint.IsBlank())
                {
                    Chunk.Paint = null;
                }

                NotePaint(Chunk);
            }
        }

        public void AddTouchedCells(List<Point> ListCell)
        {
            ListCell.AddRange(DicWaitingByCell.Keys);
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }

            foreach (Point Cell in new List<Point>(DicWaitingByCell.Keys))
            {
                MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
                GroundPaint Replaced = Chunk.Paint;
                Chunk.Paint = DicWaitingByCell[Cell];
                DicWaitingByCell[Cell] = Replaced;
                NotePaint(Chunk);
            }

            return true;
        }

        private void NotePaint(MapInfo Chunk)
        {
            Chunk.PaintRevision++;
            Slot.Meadows.HoldPaint(Chunk, Slot.ChunkSize);
            Slot.LooksNeedSave = true;
            WorldStream.QueueChunkSave(Chunk);
        }
    }
}
