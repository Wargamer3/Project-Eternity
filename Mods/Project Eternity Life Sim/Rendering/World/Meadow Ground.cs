using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The looks of the meadow zones over the whole world as one texture, for the ground: the tint of the grass in the color of its first half and the share of
    // earth in its alpha, then in its second half the shares of moss and sand.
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

        // Around the eye, the looks are kept in finer cells too: a path or a yard is narrower than the cells of the whole world.
        private const float NearCell = 32f;
        private const int NearSide = 512;
        // How far the eye goes before the finer cells follow it.
        private const float NearStep = 2048f;

        private static readonly MeadowLook[] ArrayNearLook = new MeadowLook[NearSide * NearSide];
        private static readonly Color[] ArrayNearColor = new Color[NearSide * NearSide * 2];
        private static Texture2D NearTexture;
        private static WorldSlot NearSlot;
        private static int NearRevision;
        private static Vector2 NearCorner;
        private static bool HasNearZone;
        // Half a row of the finer cells, as a share of their texture.
        public const float NearHalfRow = 0.5f / (NearSide * 2);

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

        // The finer cells around the eye, on the same terms. Returns null where no zone comes near.
        public static Texture2D GetNearTexture(GraphicsDevice Device, Vector2 Eye, out Vector4 Frame)
        {
            Frame = Vector4.Zero;
            WorldSlot Slot = WorldStream.Slot;
            if (LandscapeView.Landscape != null || Slot == null)
            {
                return null;
            }

            Vector2 Middle = new Vector2(MathF.Round(Eye.X / NearStep), MathF.Round(Eye.Y / NearStep)) * NearStep;
            Vector2 Corner = Middle - new Vector2(NearSide * NearCell * 0.5f);
            bool IsLost = NearTexture != null && (NearTexture.IsDisposed || NearTexture.GraphicsDevice != Device);
            if (Slot != NearSlot || Slot.Meadows.Revision != NearRevision || Corner != NearCorner || IsLost)
            {
                BuildNear(Device, Slot, Corner);
            }

            if (!HasNearZone)
            {
                return null;
            }

            Frame = new Vector4(NearCorner.X, NearCorner.Y, 1f / (NearSide * NearCell), 1f / (NearSide * NearCell));
            return NearTexture;
        }

        // Each zone covers those before it, as in WorldMeadows.GetLook, over the cells it reaches.
        private static void BuildNear(GraphicsDevice Device, WorldSlot Slot, Vector2 Corner)
        {
            NearSlot = Slot;
            NearRevision = Slot.Meadows.Revision;
            NearCorner = Corner;
            HasNearZone = false;
            foreach (MeadowZone NearZone in Slot.Meadows.GetZonesIn(Corner, Corner + new Vector2(NearSide * NearCell)))
            {
                if (!NearZone.ChangesGroundColor())
                {
                    continue;
                }

                if (!HasNearZone)
                {
                    HasNearZone = true;
                    Array.Fill(ArrayNearLook, WorldMeadows.CommonLook);
                }

                CoverCells(NearZone, Corner);
            }

            if (!HasNearZone)
            {
                return;
            }

            for (int C = 0; C < ArrayNearLook.Length; C++)
            {
                ArrayNearColor[C] = GetColor(ArrayNearLook[C]);
                ArrayNearColor[ArrayNearLook.Length + C] = GetShareColor(ArrayNearLook[C]);
            }

            if (NearTexture == null || NearTexture.IsDisposed || NearTexture.GraphicsDevice != Device)
            {
                NearTexture = new Texture2D(Device, NearSide, NearSide * 2, false, SurfaceFormat.Color);
            }

            NearTexture.SetData(ArrayNearColor);
        }

        private static void CoverCells(MeadowZone NearZone, Vector2 Corner)
        {
            int FirstX = 0;
            int FirstZ = 0;
            int LastX = NearSide - 1;
            int LastZ = NearSide - 1;
            if (NearZone.GetBounds(out Vector2 Low, out Vector2 High))
            {
                FirstX = Math.Max(FirstX, Convert.ToInt32(MathF.Floor((Low.X - Corner.X) / NearCell)));
                FirstZ = Math.Max(FirstZ, Convert.ToInt32(MathF.Floor((Low.Y - Corner.Y) / NearCell)));
                LastX = Math.Min(LastX, Convert.ToInt32(MathF.Floor((High.X - Corner.X) / NearCell)));
                LastZ = Math.Min(LastZ, Convert.ToInt32(MathF.Floor((High.Y - Corner.Y) / NearCell)));
            }

            for (int Z = FirstZ; Z <= LastZ; Z++)
            {
                for (int X = FirstX; X <= LastX; X++)
                {
                    float Share = NearZone.GetShare(Corner + new Vector2(X + 0.5f, Z + 0.5f) * NearCell);
                    if (Share > 0f)
                    {
                        int Cell = Z * NearSide + X;
                        ArrayNearLook[Cell] = MeadowLook.Blend(ArrayNearLook[Cell], NearZone.Look, Share);
                    }
                }
            }
        }

        // Half a row of the looks of the whole world, as a share of their texture. 0 for the land of a dungeon, whose looks have no second half.
        public static float GetHalfRow()
        {
            if (LandscapeView.Landscape != null || LookTexture == null)
            {
                return 0f;
            }

            return 0.5f / LookTexture.Height;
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
                if (ActiveZone.ChangesGroundColor())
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
            Color[] ArrayLook = new Color[Width * Height * 2];
            Array.Fill(ArrayLook, GetColor(WorldMeadows.CommonLook), 0, Width * Height);
            foreach (MeadowZone ColoredZone in ListColoredZone)
            {
                PaintZone(ColoredZone, ListColoredZone, Corner, Cell, Width, Height, ArrayLook);
            }

            LookTexture = new Texture2D(Device, Width, Height * 2, false, SurfaceFormat.Color);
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
                    MeadowLook Look = WorldMeadows.GetLook(ListColoredZone, Place);
                    ArrayLook[Z * Width + X] = GetColor(Look);
                    ArrayLook[(Height + Z) * Width + X] = GetShareColor(Look);
                }
            }
        }

        private static Color GetColor(MeadowLook Look)
        {
            return new Color(new Vector4(Look.Tint / FullTint, Look.BareShare));
        }

        private static Color GetShareColor(MeadowLook Look)
        {
            return new Color(new Vector4(Look.GroundShares, 0f, 0f));
        }
    }
}
