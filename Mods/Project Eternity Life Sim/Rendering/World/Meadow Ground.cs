using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The looks of the ground over the whole world as one texture, and those around the eye as another with finer cells. Each has three pictures over one another:
    // the tint of the grass with the share of earth in its alpha, the shares of the first four layers, then those of the others with the missing snow.
    public static class MeadowGround
    {
        public const int RowCount = 3;
        private const float SmallestCell = 256f;
        private const int LargestSide = 2048;

        private static Texture2D LookTexture;
        private static Vector4 LookFrame;
        private static WorldSlot BuiltSlot;
        private static int BuiltRevision;

        // How far the eye goes before the finer cells follow it.
        private const float NearStep = 2048f;

        private static Texture2D NearTexture;
        // Those shown, and those being worked out for a new place or after a change. Null for none.
        private static NearGroundLooks NearLooks;
        private static NearGroundLooks PendingLooks;

        // A ground position maps to its texture coordinate as (position - Frame.xy) * Frame.zw. Returns null when nothing changes the ground. An open dungeon floor
        // has its own, with the first picture alone.
        public static Texture2D GetTexture(GraphicsDevice Device, out Vector4 Frame)
        {
            if (LandscapeView.Landscape != null)
            {
                return LandscapeView.Landscape.Look.GetTexture(Device, out Frame);
            }

            WorldSlot Slot = WorldStream.Slot;
            if (Slot != BuiltSlot || (Slot != null && Slot.Meadows.Revision != BuiltRevision) || (LookTexture != null && LookTexture.GraphicsDevice != Device))
            {
                Build(Device, Slot);
            }

            Frame = LookFrame;
            return LookTexture;
        }

        // How many pictures follow the first in the texture of the whole world, and in the one around the eye.
        public static Vector2 GetShareRows()
        {
            if (LandscapeView.Landscape != null)
            {
                return new Vector2(0f, RowCount - 1);
            }

            return new Vector2(RowCount - 1);
        }

        // Half a row of texels of each, as a share of the texture.
        public static Vector2 GetHalfRows(Texture2D WorldLooks)
        {
            float WorldHalfRow = 0f;
            if (WorldLooks != null)
            {
                WorldHalfRow = 0.5f / WorldLooks.Height;
            }

            return new Vector2(WorldHalfRow, 0.5f / (NearGroundLooks.CellsAcross * RowCount));
        }

        // The finer cells around the eye, on the same terms. Returns null where nothing changes the ground.
        public static Texture2D GetNearTexture(GraphicsDevice Device, Vector2 Eye, out Vector4 Frame)
        {
            Frame = Vector4.Zero;
            WorldSlot Slot = WorldStream.Slot;
            if (LandscapeView.Landscape != null || Slot == null)
            {
                return null;
            }

            Vector2 Middle = new Vector2(MathF.Round(Eye.X / NearStep), MathF.Round(Eye.Y / NearStep)) * NearStep;
            Vector2 Corner = Middle - new Vector2(NearGroundLooks.Span * 0.5f);
            HoldNearLooks(Device, Slot, Corner);
            if (NearLooks == null || !NearLooks.HasLooks())
            {
                return null;
            }

            Frame = new Vector4(NearLooks.Corner.X, NearLooks.Corner.Y, 1f / NearGroundLooks.Span, 1f / NearGroundLooks.Span);
            return NearTexture;
        }

        private static void HoldNearLooks(GraphicsDevice Device, WorldSlot Slot, Vector2 Corner)
        {
            if (NearLooks != null && NearLooks.Slot != Slot)
            {
                NearLooks = null;
                PendingLooks = null;
            }

            // Where nothing changes the ground, there is no texture to lose.
            bool IsLost = NearLooks != null && NearLooks.HasLooks() && (NearTexture == null || NearTexture.IsDisposed || NearTexture.GraphicsDevice != Device);
            if (PendingLooks == null && (NearLooks == null || IsLost || NearLooks.Corner != Corner || NearLooks.Revision != Slot.Meadows.Revision || HasReadPaint(Slot)))
            {
                PendingLooks = new NearGroundLooks(Slot, Corner);
                // A world that just opened, or a place far from the last one, has nothing else to show.
                if (NearLooks == null || IsLost || Vector2.Distance(NearLooks.Corner, Corner) > NearGroundLooks.Span * 0.5f)
                {
                    PendingLooks.Building.Wait();
                }
            }

            if (PendingLooks == null || !PendingLooks.Building.IsCompleted)
            {
                return;
            }

            PendingLooks.Building.GetAwaiter().GetResult();
            NearLooks = PendingLooks;
            PendingLooks = null;
            if (!NearLooks.HasLooks())
            {
                return;
            }

            UploadNearLooks(Device);
        }

        // Whether a painted chunk it shows with the large cells has been read since.
        private static bool HasReadPaint(WorldSlot Slot)
        {
            int ReadCount = 0;
            foreach (KeyValuePair<Point, GroundPaintSummary> PaintEntry in Slot.Meadows.DicPaintByCell)
            {
                Vector2 ChunkCorner = PaintEntry.Key.ToVector2() * Slot.ChunkSize;
                Vector2 Beside = ChunkCorner - NearLooks.Corner;
                if (Beside.X >= NearGroundLooks.Span || Beside.Y >= NearGroundLooks.Span || Beside.X <= -Slot.ChunkSize || Beside.Y <= -Slot.ChunkSize)
                {
                    continue;
                }

                MapInfo Chunk;
                if (WorldStream.ByCoord.TryGetValue(WorldStream.Key(PaintEntry.Key.X, PaintEntry.Key.Y), out Chunk) && Chunk.Paint != null)
                {
                    ReadCount++;
                }
            }

            return ReadCount > NearLooks.ReadChunkCount;
        }

        // Gives the finer cells the paint a stroke of the brush is changing in a chunk, so that RefreshNear shows it before the stroke ends.
        public static void HoldNearPaint(GraphicsDevice Device, Point Cell, GroundPaint Paint)
        {
            if (NearLooks == null)
            {
                return;
            }

            bool HadLooks = NearLooks.HasLooks();
            NearLooks.HoldPaint(Cell, Paint);
            // Without anything to show, the cells had not been worked out.
            if (!HadLooks)
            {
                NearLooks.FillAll();
                UploadNearLooks(Device);
            }
        }

        private static void UploadNearLooks(GraphicsDevice Device)
        {
            if (NearTexture == null || NearTexture.IsDisposed || NearTexture.GraphicsDevice != Device)
            {
                NearTexture = new Texture2D(Device, NearGroundLooks.CellsAcross, NearGroundLooks.CellsAcross * RowCount, false, SurfaceFormat.Color);
            }

            NearTexture.SetData(NearLooks.ArrayColor);
        }

        // Shows at once what a stroke of the brush changed around a place of the world.
        public static void RefreshNear(Vector2 Center, float Radius)
        {
            if (NearLooks == null || !NearLooks.HasLooks())
            {
                return;
            }

            Vector2 Low = (Center - new Vector2(Radius) - NearLooks.Corner) / NearGroundLooks.CellSize;
            Vector2 High = (Center + new Vector2(Radius) - NearLooks.Corner) / NearGroundLooks.CellSize;
            int FirstColumn = Math.Max(0, Convert.ToInt32(MathF.Floor(Low.X)));
            int FirstRow = Math.Max(0, Convert.ToInt32(MathF.Floor(Low.Y)));
            int LastColumn = Math.Min(NearGroundLooks.CellsAcross - 1, Convert.ToInt32(MathF.Floor(High.X)));
            int LastRow = Math.Min(NearGroundLooks.CellsAcross - 1, Convert.ToInt32(MathF.Floor(High.Y)));
            if (LastColumn < FirstColumn || LastRow < FirstRow)
            {
                return;
            }

            Rectangle Cells = new Rectangle(FirstColumn, FirstRow, LastColumn - FirstColumn + 1, LastRow - FirstRow + 1);
            NearLooks.Fill(Cells);
            Color[] ArrayPart = new Color[Cells.Width * Cells.Height];
            for (int L = 0; L < RowCount; L++)
            {
                for (int R = 0; R < Cells.Height; R++)
                {
                    int First = ((L * NearGroundLooks.CellsAcross) + Cells.Y + R) * NearGroundLooks.CellsAcross + Cells.X;
                    Array.Copy(NearLooks.ArrayColor, First, ArrayPart, R * Cells.Width, Cells.Width);
                }

                NearTexture.SetData(0, new Rectangle(Cells.X, Cells.Y + L * NearGroundLooks.CellsAcross, Cells.Width, Cells.Height), ArrayPart, 0, ArrayPart.Length);
            }
        }

        // Only the part of the world whose ground changes, with a common cell around it: the texture goes on with its edges past it.
        private static void Build(GraphicsDevice Device, WorldSlot Slot)
        {
            BuiltSlot = Slot;
            LookFrame = Vector4.Zero;
            if (LookTexture != null)
            {
                LookTexture.Dispose();
                LookTexture = null;
            }

            if (Slot == null)
            {
                return;
            }

            BuiltRevision = Slot.Meadows.Revision;
            Vector2 WorldLow = new Vector2(Slot.ChunkMinX, Slot.ChunkMinZ) * Slot.ChunkSize;
            Vector2 WorldHigh = new Vector2(Slot.ChunkMaxX + 1, Slot.ChunkMaxZ + 1) * Slot.ChunkSize;
            Vector2 Low = WorldHigh;
            Vector2 High = WorldLow;
            List<MeadowZone> ListColoredZone = new List<MeadowZone>();
            foreach (MeadowZone ActiveZone in Slot.Meadows.ListZone)
            {
                if (!ActiveZone.ChangesGround())
                {
                    continue;
                }

                ListColoredZone.Add(ActiveZone);
                Vector2 ZoneLow;
                Vector2 ZoneHigh;
                if (!ActiveZone.GetBounds(out ZoneLow, out ZoneHigh))
                {
                    ZoneLow = WorldLow;
                    ZoneHigh = WorldHigh;
                }

                Low = Vector2.Min(Low, ZoneLow);
                High = Vector2.Max(High, ZoneHigh);
            }

            foreach (Point PaintedCell in Slot.Meadows.DicPaintByCell.Keys)
            {
                Low = Vector2.Min(Low, PaintedCell.ToVector2() * Slot.ChunkSize);
                High = Vector2.Max(High, (PaintedCell.ToVector2() + Vector2.One) * Slot.ChunkSize);
            }

            Low = Vector2.Max(Low, WorldLow);
            High = Vector2.Min(High, WorldHigh);
            if (High.X <= Low.X || High.Y <= Low.Y)
            {
                return;
            }

            float Cell = Math.Max(SmallestCell, Math.Max(High.X - Low.X, High.Y - Low.Y) / (LargestSide - 4));
            // The cells stay on the same grid, that of the chunks, whatever part they cover.
            Vector2 Corner = new Vector2(MathF.Floor(Low.X / Cell) - 1f, MathF.Floor(Low.Y / Cell) - 1f) * Cell;
            int Width = Convert.ToInt32(MathF.Ceiling((High.X - Corner.X) / Cell)) + 1;
            int Height = Convert.ToInt32(MathF.Ceiling((High.Y - Corner.Y) / Cell)) + 1;
            MeadowLook[] ArrayLook = new MeadowLook[Width * Height];
            Array.Fill(ArrayLook, WorldMeadows.CommonLook);
            foreach (MeadowZone ColoredZone in ListColoredZone)
            {
                CoverWithZone(ColoredZone, Corner, Cell, Width, Height, ArrayLook);
            }

            foreach (KeyValuePair<Point, GroundPaintSummary> PaintEntry in Slot.Meadows.DicPaintByCell)
            {
                CoverWithPaint(PaintEntry.Value.Cells, PaintEntry.Key.ToVector2() * Slot.ChunkSize, Slot.ChunkSize, Corner, Cell, Width, Height, ArrayLook);
            }

            Color[] ArrayColor = new Color[ArrayLook.Length * RowCount];
            for (int L = 0; L < RowCount; L++)
            {
                for (int C = 0; C < ArrayLook.Length; C++)
                {
                    ArrayColor[L * ArrayLook.Length + C] = GetRowColor(ArrayLook[C], L);
                }
            }

            LookTexture = new Texture2D(Device, Width, Height * RowCount, false, SurfaceFormat.Color);
            LookTexture.SetData(ArrayColor);
            LookFrame = new Vector4(Corner.X, Corner.Y, 1f / (Width * Cell), 1f / (Height * Cell));
        }

        // Each zone covers those before it, as in WorldMeadows.GetLook, over the cells it reaches.
        private static void CoverWithZone(MeadowZone ColoredZone, Vector2 Corner, float Cell, int Width, int Height, MeadowLook[] ArrayLook)
        {
            Rectangle Reached = new Rectangle(0, 0, Width, Height);
            Vector2 Low;
            Vector2 High;
            if (ColoredZone.GetBounds(out Low, out High))
            {
                Reached = GetCells(Low, High, Corner, Cell, Width, Height);
            }

            for (int R = Reached.Top; R < Reached.Bottom; R++)
            {
                for (int C = Reached.Left; C < Reached.Right; C++)
                {
                    float Share = ColoredZone.GetShare(Corner + new Vector2(C + 0.5f, R + 0.5f) * Cell);
                    if (Share > 0f)
                    {
                        ArrayLook[R * Width + C] = ColoredZone.GetLookOver(ArrayLook[R * Width + C], Share);
                    }
                }
            }
        }

        private static void CoverWithPaint(GroundPaint Paint, Vector2 ChunkCorner, float ChunkSize, Vector2 Corner, float Cell, int Width, int Height, MeadowLook[] ArrayLook)
        {
            Rectangle Reached = GetCells(ChunkCorner, ChunkCorner + new Vector2(ChunkSize - 1f), Corner, Cell, Width, Height);
            float SiteScale = Paint.CellsAcross * GroundPaint.CellSize / ChunkSize;
            for (int R = Reached.Top; R < Reached.Bottom; R++)
            {
                for (int C = Reached.Left; C < Reached.Right; C++)
                {
                    Vector2 Site = (Corner + new Vector2(C + 0.5f, R + 0.5f) * Cell - ChunkCorner) * SiteScale;
                    ArrayLook[R * Width + C] = Paint.GetLookOver(ArrayLook[R * Width + C], Site);
                }
            }
        }

        private static Rectangle GetCells(Vector2 Low, Vector2 High, Vector2 Corner, float Cell, int Width, int Height)
        {
            int FirstColumn = Math.Clamp(Convert.ToInt32(MathF.Floor((Low.X - Corner.X) / Cell)), 0, Width - 1);
            int FirstRow = Math.Clamp(Convert.ToInt32(MathF.Floor((Low.Y - Corner.Y) / Cell)), 0, Height - 1);
            int LastColumn = Math.Clamp(Convert.ToInt32(MathF.Floor((High.X - Corner.X) / Cell)), 0, Width - 1);
            int LastRow = Math.Clamp(Convert.ToInt32(MathF.Floor((High.Y - Corner.Y) / Cell)), 0, Height - 1);
            return new Rectangle(FirstColumn, FirstRow, LastColumn - FirstColumn + 1, LastRow - FirstRow + 1);
        }

        // One of the three texels a look fills, one in each picture.
        public static Color GetRowColor(MeadowLook Look, int Row)
        {
            switch (Row)
            {
                case 0:
                    return new Color(new Vector4(Look.Tint / GroundPaint.FullTint, Look.BareShare));

                case 1:
                    return new Color(Look.FirstLayers);

                default:
                    return new Color(new Vector4(Look.LastLayers, Look.MissingSnow));
            }
        }
    }
}
