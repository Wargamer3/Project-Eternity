using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The looks of the ground around the eye, one cell to a metre: a path or a yard is narrower than the cells of the whole world. They are worked out beside the
    // game, which goes on with those it has until they are ready.
    public sealed class NearGroundLooks
    {
        public const float CellSize = GroundPaint.CellSize;
        public const int CellsAcross = 512;
        public const float Span = CellsAcross * CellSize;

        public readonly WorldSlot Slot;
        public readonly int Revision;
        // The corner of the first cell, in the world.
        public readonly Vector2 Corner;
        // How many of the chunks it reaches were read when it was started: the others only have the large cells of their paint.
        public readonly int ReadChunkCount;
        private readonly float ChunkSize;
        private readonly List<MeadowZone> ListZone;
        // The paint of each painted chunk it reaches: the paint itself once the chunk is read, or else its large cells.
        private readonly Dictionary<Point, GroundPaint> DicPaintByCell;
        // Three rows of cells over one another, as Height Triplanar.fx reads them.
        public readonly Color[] ArrayColor;
        public readonly Task Building;

        public NearGroundLooks(WorldSlot Slot, Vector2 Corner)
        {
            this.Slot = Slot;
            this.Corner = Corner;
            Revision = Slot.Meadows.Revision;
            ChunkSize = Slot.ChunkSize;
            ListZone = new List<MeadowZone>();
            foreach (MeadowZone NearZone in Slot.Meadows.GetZonesIn(Corner, Corner + new Vector2(Span)))
            {
                if (NearZone.ChangesGround())
                {
                    ListZone.Add(NearZone);
                }
            }

            DicPaintByCell = new Dictionary<Point, GroundPaint>();
            foreach (KeyValuePair<Point, GroundPaintSummary> PaintEntry in Slot.Meadows.DicPaintByCell)
            {
                Vector2 ChunkCorner = PaintEntry.Key.ToVector2() * ChunkSize;
                if (ChunkCorner.X >= Corner.X + Span || ChunkCorner.Y >= Corner.Y + Span || ChunkCorner.X + ChunkSize <= Corner.X || ChunkCorner.Y + ChunkSize <= Corner.Y)
                {
                    continue;
                }

                GroundPaint Paint = PaintEntry.Value.Cells;
                MapInfo Chunk;
                if (WorldStream.ByCoord.TryGetValue(WorldStream.Key(PaintEntry.Key.X, PaintEntry.Key.Y), out Chunk) && Chunk.Paint != null)
                {
                    Paint = Chunk.Paint;
                    ReadChunkCount++;
                }

                DicPaintByCell.Add(PaintEntry.Key, Paint);
            }

            ArrayColor = new Color[CellsAcross * CellsAcross * MeadowGround.RowCount];
            Building = Task.CompletedTask;
            if (HasLooks())
            {
                Building = Task.Run(FillAll);
            }
        }

        public bool HasLooks()
        {
            return ListZone.Count > 0 || DicPaintByCell.Count > 0;
        }

        public void FillAll()
        {
            Fill(new Rectangle(0, 0, CellsAcross, CellsAcross));
        }

        // Takes the paint the brush is changing in a chunk, once the looks are worked out.
        public void HoldPaint(Point Cell, GroundPaint Paint)
        {
            DicPaintByCell[Cell] = Paint;
        }

        // Works out the cells of a part again, after a stroke of the brush.
        public void Fill(Rectangle Cells)
        {
            for (int R = Cells.Top; R < Cells.Bottom; R++)
            {
                for (int C = Cells.Left; C < Cells.Right; C++)
                {
                    Vector2 Place = Corner + new Vector2(C + 0.5f, R + 0.5f) * CellSize;
                    MeadowLook Look = GetPaintedLook(WorldMeadows.GetLook(ListZone, Place), Place);
                    int Cell = R * CellsAcross + C;
                    for (int L = 0; L < MeadowGround.RowCount; L++)
                    {
                        ArrayColor[L * CellsAcross * CellsAcross + Cell] = MeadowGround.GetRowColor(Look, L);
                    }
                }
            }
        }

        private MeadowLook GetPaintedLook(MeadowLook Look, Vector2 Place)
        {
            if (DicPaintByCell.Count == 0)
            {
                return Look;
            }

            Point Cell = new Point(Convert.ToInt32(MathF.Floor(Place.X / ChunkSize)), Convert.ToInt32(MathF.Floor(Place.Y / ChunkSize)));
            GroundPaint Paint;
            if (!DicPaintByCell.TryGetValue(Cell, out Paint))
            {
                return Look;
            }

            // The large cells stand in for the paint: their place counts in cells of a metre all the same.
            Vector2 Site = (Place - Cell.ToVector2() * ChunkSize) * (Paint.CellsAcross * CellSize / ChunkSize);
            return Paint.GetLookOver(Look, Site);
        }
    }
}
