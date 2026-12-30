using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class TerrainMaterials
    {
        static readonly HashSet<string> Missing;
        const string TextureRoot = "Life Sim/Assets/Textures";
        static byte[][] Heights;
        static float[] Means;
        static int Width, Height;
        static bool Tried;
        public const float TileSize = 26f;

        static TerrainMaterials()
        {
            Missing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        public static string TexturePath(string Relative)
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", TextureRoot, Relative);
        }

        internal static Texture2D LoadTexture(ContentManager Content, string Name)
        {
            string Asset = TextureRoot + "/" + Name;
            try
            {
                return Content.Load<Texture2D>(Asset);
            }
            catch (ContentLoadException Error)
            {
                ReportMissing(Asset, Error.Message);
                return null;
            }
        }

        public static void ReportMissing(string PathName, string Reason = null)
        {
            if (!Missing.Add(PathName))
            {
                return;
            }
        
            string MessageAdjustment;

            if (Reason == null)
            {
                MessageAdjustment = "";
            }
            else
            {
                MessageAdjustment = " (" + Reason + ")";
            }

            string Message = "Life Sim texture unavailable: " + PathName + (MessageAdjustment);
            Trace.TraceWarning(Message);
            if (string.IsNullOrEmpty(PictureOptions.RenderDiagnostic))
            {
                PictureOptions.RenderDiagnostic = Message;
            }
        }
        // Sea level is in world units. Scaling beach depth with a continent's full
        // mountain relief would put dry beach sand hundreds of units up its hills.
        public static float ShoreScale
        {
            get
            {
                if (WorldStream.Slot == null)
                {
                    return 1f;
                }
                return MathHelper.Clamp(WorldStream.Slot.ElevationScale, 1f, 4f);
            }
        }

        // The same for one ground: the land of an open dungeon floor has its own.
        public static float GetShoreScale(HeightField Ground)
        {
            if (Ground.Land != null)
            {
                return Ground.Land.ShoreScale;
            }

            return ShoreScale;
        }

        // One unmixed albedo per terrain material, in the color atlas's order: the atlas mip where each material is a single texel.
        public static void ReadMaterialColors(GraphicsDevice Device, Color[] ArrayMaterials)
        {
            Texture2D Atlas = LifeSimRenderResources.Get(Device).GetSurfaceTexture("Prepared/Color", new Color(120, 110, 80));
            int MaterialMip = Math.Max(0, Atlas.LevelCount - 3);
            if (Atlas.Format == SurfaceFormat.Color && (Atlas.Width >> MaterialMip) == 4 && (Atlas.Height >> MaterialMip) == 2)
            {
                Atlas.GetData(MaterialMip, null, ArrayMaterials, 0, ArrayMaterials.Length);
            }
            else
            {
                Array.Fill(ArrayMaterials, new Color(120, 110, 80));
            }
        }

        // Scale is the ground's own, as GetShoreScale gives it.
        public static Vector4 SoilMix(float WorldHeight, float NormalY, float Wet, float Scale)
        {
            float H = Ocean.Level + (WorldHeight - Ocean.Level) / Scale;
            float Slope = (float)Math.Sqrt(Math.Max(0, 1 - NormalY * NormalY)) / Math.Max(NormalY, 0.001f);
            float Sand = (1 - Smooth(Ocean.Level + 4.5f, Ocean.Level + 8f, H)) * (1 - Smooth(0.1f, 0.38f, Slope));
            float Beach = 1 - Smooth(Ocean.Level + 0.3f, Ocean.Level + 4.5f, H);
            float Damp = MathHelper.Clamp(Wet, 0, 1);
            return new Vector4(1 - Sand, Sand * (1 - Beach), Sand * Beach * (1 - Damp), Sand * Beach * Damp);
        }
        public static float MeadowWeight(float WorldHeight, float NormalY, float Scale)
        {
            float Elevation = Ocean.Level + (WorldHeight - Ocean.Level) / Scale;
            return Smooth(13f, 17f, Elevation) * Smooth(0.84f, 0.96f, NormalY);
        }

        static float Smooth(float A, float B, float V)
        {
            float T = MathHelper.Clamp((V - A) / (B - A), 0, 1); return T * T * (3 - 2 * T);
        }

        // Sample the X channel of Height Triplanar's CellOffset at the same world-space lattice points.
        private static float MeadowCorner(float X, float Z)
        {
            Vector3 Hash = new Vector3(X * 0.1031f, Z * 0.1030f, X * 0.0973f);
            Hash -= new Vector3(MathF.Floor(Hash.X), MathF.Floor(Hash.Y), MathF.Floor(Hash.Z));
            float Offset = Vector3.Dot(Hash, new Vector3(Hash.Y, Hash.Z, Hash.X) + new Vector3(33.33f));
            Hash += new Vector3(Offset);
            float Value = (Hash.X + Hash.Y) * Hash.Z;
            return Value - MathF.Floor(Value);
        }

        internal static Color GrassGroundColor(float WorldX, float WorldZ, Color[] ArrayMaterials, Vector4 Blend, Vector4 Soil, float Meadow)
        {
            float X = WorldX * 0.00083f;
            float Z = WorldZ * 0.00083f;
            float Column = MathF.Floor(X);
            float Row = MathF.Floor(Z);
            float Across = MathHelper.SmoothStep(0f, 1f, X - Column);
            float Along = MathHelper.SmoothStep(0f, 1f, Z - Row);
            float North = MathHelper.Lerp(MeadowCorner(Column, Row), MeadowCorner(Column + 1f, Row), Across);
            float South = MathHelper.Lerp(MeadowCorner(Column, Row + 1f), MeadowCorner(Column + 1f, Row + 1f), Across);
            float Variation = MathHelper.Lerp(North, South, Along);
            Vector3 Grass = ArrayMaterials[0].ToVector3();
            float Value = Vector3.Dot(Grass, new Vector3(0.27f, 0.62f, 0.11f));
            Vector3 MeadowColor = Vector3.Lerp(Grass, new Vector3(Value), 0.16f) * Vector3.Lerp(new Vector3(0.74f, 0.85f, 1.06f), new Vector3(0.98f, 1.04f, 1.18f), Variation);
            Vector3 Ground = MeadowColor * (new Vector3(Blend.X) + new Vector3(1.02f, 0.99f, 0.94f) * Meadow);
            Ground += ArrayMaterials[1].ToVector3() * (Soil.X - Meadow) + ArrayMaterials[2].ToVector3() * Blend.Z + ArrayMaterials[3].ToVector3() * Soil.Y;
            Ground += ArrayMaterials[4].ToVector3() * Soil.Z + ArrayMaterials[5].ToVector3() * Soil.W + ArrayMaterials[7].ToVector3() * Blend.W;
            return new Color(Ground);
        }
        public static float Relief(Vector2 World, HeightVertex Vertex, float Scale)
        {
            EnsureHeights();
            if (Heights == null)
            {
                return 0;
            }
        
            Vector4 Soil = SoilMix(Vertex.Position.Y, Vertex.Normal.Y, Vertex.Wet, Scale);
            float Meadow = Soil.X * MeadowWeight(Vertex.Position.Y, Vertex.Normal.Y, Scale);
            float Value = Sample(0, World) * (Vertex.Blend.X + Vertex.Blend.Y * Meadow) + Sample(2, World) * Vertex.Blend.Z;
            Value += Vertex.Blend.Y * (Sample(1, World) * (Soil.X - Meadow) + Sample(3, World) * Soil.Y + Sample(4, World) * Soil.Z + Sample(5, World) * Soil.W);
            return MathHelper.Clamp(Value * 2, -1, 1);
        }
        static float Sample(int Material, Vector2 World)
        {
            float U = World.X / TileSize, V = World.Y / TileSize;
            float X = (U - (float)Math.Floor(U)) * Width - 0.5f;
            float Y = (V - (float)Math.Floor(V)) * Height - 0.5f;
            int IX = (int)Math.Floor(X), IY = (int)Math.Floor(Y);
            int X0 = (IX % Width + Width) % Width, Y0 = (IY % Height + Height) % Height;
            int X1 = (X0 + 1) % Width, Y1 = (Y0 + 1) % Height;
            byte[] ArrayData = Heights[Material];
            return MathHelper.Lerp(MathHelper.Lerp(ArrayData[Y0 * Width + X0], ArrayData[Y0 * Width + X1], X - IX), MathHelper.Lerp(ArrayData[Y1 * Width + X0], ArrayData[Y1 * Width + X1], X - IX),
                Y - IY) / 255f - Means[Material];
        }
        static void EnsureHeights()
        {
            if (Tried)
            {
                return;
            }
        
            Tried = true;
            string PathName = TexturePath(Path.Combine("Prepared", "Heights.bin"));
            try
            {
                using BinaryReader BR = new BinaryReader(File.OpenRead(PathName));
                if (new string (BR.ReadChars(4)) != "LSH1")
                {
                    throw new InvalidDataException("Height map header");
                }
        
                Width = BR.ReadInt32();
                Height = BR.ReadInt32();
                int Count = BR.ReadInt32();
                if (Width < 2 || Width > 1024 || Height < 2 || Height > 1024 || Count != 6)
                {
                    throw new InvalidDataException("Height map dimensions");
                }
        
                byte[][] ArrayMaps = new byte[Count][];
                Means = new float[Count];
                for (int I = 0; I < Count; I++)
                {
                    ArrayMaps[I] = BR.ReadBytes(Width * Height);
                    if (ArrayMaps[I].Length != Width * Height)
                    {
                        throw new EndOfStreamException();
                    }
        
                    double Sum = 0;
                    foreach (byte Value in ArrayMaps[I])
                    {
                        Sum += Value;
                    }
        
                    Means[I] = (float)(Sum / (Width * Height * 255d));
                }
        
                Heights = ArrayMaps;
            }
            catch (Exception Error)
            {
                ReportMissing(PathName, Error.Message);
            }
        }
    }
}
