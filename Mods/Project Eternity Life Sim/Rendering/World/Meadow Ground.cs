using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The looks of the meadow zones over the whole world as one texture, for the ground: the tint of the grass in its color and the share of earth in its alpha.
    public static class MeadowGround
    {
        private const float SmallestCell = 256f;
        private const int LargestSide = 2048;
        // The tint a full color channel stands for. It leaves the common grass exactly as it is.
        private const float FullTint = 255f / 128f;

        private static Texture2D LookTexture;
        private static Vector4 LookFrame;
        private static WorldSlot BuiltSlot;
        private static int BuiltRevision;

        // A ground position maps to its texture coordinate as (position - Frame.xy) * Frame.zw. Returns null when no zone changes the color of the ground. An open dungeon floor has its own.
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
            List<MeadowZone> ListColoredZone = new List<MeadowZone>();
            foreach (MeadowZone ActiveZone in Slot.Meadows.ListZone)
            {
                if (ActiveZone.Look.Tint != Vector3.One || ActiveZone.Look.BareShare > 0f)
                {
                    ListColoredZone.Add(ActiveZone);
                }
            }

            if (ListColoredZone.Count == 0)
            {
                return;
            }

            Vector2 Corner = new Vector2(Slot.ChunkMinX, Slot.ChunkMinZ) * Slot.ChunkSize;
            Vector2 Span = new Vector2(Slot.ChunkMaxX - Slot.ChunkMinX + 1, Slot.ChunkMaxZ - Slot.ChunkMinZ + 1) * Slot.ChunkSize;
            float Cell = Math.Max(SmallestCell, Math.Max(Span.X, Span.Y) / LargestSide);
            int Width = Convert.ToInt32(MathF.Ceiling(Span.X / Cell));
            int Height = Convert.ToInt32(MathF.Ceiling(Span.Y / Cell));
            Color[] ArrayLook = new Color[Width * Height];
            Array.Fill(ArrayLook, GetColor(WorldMeadows.CommonLook));
            foreach (MeadowZone ColoredZone in ListColoredZone)
            {
                PaintZone(ColoredZone, ListColoredZone, Corner, Cell, Width, Height, ArrayLook);
            }

            LookTexture = new Texture2D(Device, Width, Height, false, SurfaceFormat.Color);
            LookTexture.SetData(ArrayLook);
            LookFrame = new Vector4(Corner.X, Corner.Y, 1f / (Width * Cell), 1f / (Height * Cell));
        }

        // Only the cells the zone reaches are worked out, each with all the zones that cover it.
        private static void PaintZone(MeadowZone ColoredZone, List<MeadowZone> ListColoredZone, Vector2 Corner, float Cell, int Width, int Height, Color[] ArrayLook)
        {
            int FirstX = 0;
            int FirstZ = 0;
            int LastX = Width - 1;
            int LastZ = Height - 1;
            Vector2 Low;
            Vector2 High;
            if (ColoredZone.GetBounds(out Low, out High))
            {
                FirstX = Math.Max(FirstX, Convert.ToInt32(MathF.Floor((Low.X - Corner.X) / Cell)));
                FirstZ = Math.Max(FirstZ, Convert.ToInt32(MathF.Floor((Low.Y - Corner.Y) / Cell)));
                LastX = Math.Min(LastX, Convert.ToInt32(MathF.Floor((High.X - Corner.X) / Cell)));
                LastZ = Math.Min(LastZ, Convert.ToInt32(MathF.Floor((High.Y - Corner.Y) / Cell)));
            }

            for (int Z = FirstZ; Z <= LastZ; Z++)
            {
                for (int X = FirstX; X <= LastX; X++)
                {
                    Vector2 Place = Corner + new Vector2(X + .5f, Z + .5f) * Cell;
                    ArrayLook[Z * Width + X] = GetColor(WorldMeadows.GetLook(ListColoredZone, Place));
                }
            }
        }

        private static Color GetColor(MeadowLook Look)
        {
            return new Color(new Vector4(Look.Tint / FullTint, Look.BareShare));
        }
    }
}
