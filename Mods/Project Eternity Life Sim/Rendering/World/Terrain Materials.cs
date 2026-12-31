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
        private static GroundPicture[] ArrayReliefPicture;
        private static Vector2[] ArrayReliefRepeat;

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

        // The color of each ground of the open world as a whole, by its place in WorldGrounds.Roles.
        public static void ReadMaterialColors(GraphicsDevice Device, Color[] ArrayMaterials)
        {
            GroundPictures Pictures = LifeSimRenderResources.Get(Device).Grounds;
            List<GroundMaterial> ListRole = GroundPictures.GetGrounds().ListRole;
            for (int M = 0; M < ArrayMaterials.Length; M++)
            {
                ArrayMaterials[M] = new Color(Pictures.GetAverageColor(ListRole[M]));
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
        // Takes the pictures the relief of the ground near the eye follows, and how far each goes, by their place in WorldGrounds.Roles.
        public static void HoldRelief(GroundPicture[] ArrayPicture, Vector2[] ArrayRepeat)
        {
            ArrayReliefRepeat = ArrayRepeat;
            ArrayReliefPicture = ArrayPicture;
        }

        public static float Relief(Vector2 World, HeightVertex Vertex, float Scale)
        {
            Vector4 Soil = SoilMix(Vertex.Position.Y, Vertex.Normal.Y, Vertex.Wet, Scale);
            float Meadow = Soil.X * MeadowWeight(Vertex.Position.Y, Vertex.Normal.Y, Scale);
            float Value = GetRelief(WorldGrounds.Roles.Grass, World) * (Vertex.Blend.X + Vertex.Blend.Y * Meadow) + GetRelief(WorldGrounds.Roles.MountainShapes, World) * Vertex.Blend.Z;
            float SoilRelief = GetRelief(WorldGrounds.Roles.Earth, World) * (Soil.X - Meadow) + GetRelief(WorldGrounds.Roles.Sand, World) * Soil.Y;
            SoilRelief += GetRelief(WorldGrounds.Roles.BeachSand, World) * Soil.Z + GetRelief(WorldGrounds.Roles.DampSand, World) * Soil.W;
            Value += Vertex.Blend.Y * SoilRelief;
            return MathHelper.Clamp(Value * 2, -1, 1);
        }

        private static float GetRelief(WorldGrounds.Roles Role, Vector2 World)
        {
            return ArrayReliefPicture[(int)Role].GetRelief(World / ArrayReliefRepeat[(int)Role]);
        }
    }
}
