using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The clouds far under a floor in the open sky, seen from above, with the land between them. Cloud Sea.fx draws them over the horizon.
    public sealed class CloudSea
    {
        // Along each side of the square of billows that repeats.
        const int BillowSize = 512;
        const float Reach = 61000f;
        const int SideCount = 48;
        // Even on a clear day there are some, and there are always gaps.
        const float LeastCover = 0.36f;
        const float MostCover = 0.8f;
        // The eye stays over them by this much.
        const float LeastDistance = 64f;

        // In units.
        readonly float Top;
        readonly float Bottom;
        readonly HalfSingle[][] ArrayBillowLevel;
        readonly VertexPosition[] ArrayCorner;
        Effect Shade;
        Texture2D Billows;

        public CloudSea(float Top, float Bottom)
        {
            this.Top = Top;
            this.Bottom = Bottom;
            ArrayBillowLevel = CreateLevels(CreateBillows());
            ArrayCorner = new VertexPosition[SideCount * 3];
        }

        // Eye in the frame of the picture.
        public void Draw(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            Vector3 Eye = Matrix.Invert(View).Translation;
            if (Eye.Y < Top + LeastDistance)
            {
                return;
            }

            EnsureResources(Device);
            for (int S = 0; S < SideCount; S++)
            {
                ArrayCorner[S * 3] = new VertexPosition(new Vector3(Eye.X, Top, Eye.Z));
                ArrayCorner[S * 3 + 1] = GetSide(Eye, S);
                ArrayCorner[S * 3 + 2] = GetSide(Eye, S + 1);
            }

            Shade.Parameters["WorldViewProj"].SetValue(View * Projection);
            Shade.Parameters["Eye"].SetValue(Eye);
            Shade.Parameters["CloudAnchor"].SetValue(new Vector2(Convert.ToSingle(WorldAnchor.X), Convert.ToSingle(WorldAnchor.Z)));
            Shade.Parameters["CloudDrift"].SetValue(SkyDraw.CloudDrift);
            Shade.Parameters["CloudTop"].SetValue(Top);
            Shade.Parameters["CloudBottom"].SetValue(Bottom);
            Shade.Parameters["CloudCover"].SetValue(MathHelper.Lerp(LeastCover, MostCover, SkyDraw.Cover));
            Shade.Parameters["SunDir"].SetValue(SkyDraw.KeyDirection);
            Shade.Parameters["SunLight"].SetValue(SkyDraw.KeyColor);
            Shade.Parameters["SkyLight"].SetValue(SkyDraw.SkyAmbient + SkyDraw.FillColor);
            Shade.Parameters["FogColor"].SetValue(SkyDraw.FogColor);
            Shade.Parameters["FogStart"].SetValue(SkyDraw.FogStart);
            Shade.Parameters["FogSpan"].SetValue(SkyDraw.FogSpan);
            Shade.Parameters["Flash"].SetValue(WeatherDraw.Light);
            Shade.Parameters["CloudBillows"].SetValue(Billows);
            Device.BlendState = BlendState.NonPremultiplied;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (EffectPass Pass in Shade.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayCorner, 0, SideCount);
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
        }

        VertexPosition GetSide(Vector3 Eye, int Side)
        {
            float Angle = MathHelper.TwoPi * Side / SideCount;
            return new VertexPosition(new Vector3(Eye.X + MathF.Cos(Angle) * Reach, Top, Eye.Z + MathF.Sin(Angle) * Reach));
        }

        void EnsureResources(GraphicsDevice Device)
        {
            if (Shade != null && Shade.GraphicsDevice == Device)
            {
                return;
            }

            Release();
            Shade = new Effect(Device, File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "CloudSea.mgfx")));
            Billows = new Texture2D(Device, BillowSize, BillowSize, true, SurfaceFormat.HalfSingle);
            for (int L = 0; L < ArrayBillowLevel.Length; L++)
            {
                Billows.SetData(L, null, ArrayBillowLevel[L], 0, ArrayBillowLevel[L].Length);
            }
        }

        public void Release()
        {
            if (Shade != null)
            {
                Shade.Dispose();
                Billows.Dispose();
                Shade = null;
            }
        }

        // How high the billows stand, from 0 to 1: round heads of every size on slow swells. The square meets itself on every side.
        static float[] CreateBillows()
        {
            float[] ArrayHeight = new float[BillowSize * BillowSize];
            Parallel.For(0, BillowSize, delegate (int Row)
            {
                for (int C = 0; C < BillowSize; C++)
                {
                    float X = (C + 0.5f) / BillowSize;
                    float Y = (Row + 0.5f) / BillowSize;
                    float Swell = GetSwell(X, Y, 4) * 0.62f + GetSwell(X, Y, 8) * 0.38f;
                    float Heads = GetHead(X, Y, 7) * 0.5f + GetHead(X, Y, 15) * 0.27f + GetHead(X, Y, 31) * 0.15f + GetHead(X, Y, 62) * 0.08f;
                    ArrayHeight[Row * BillowSize + C] = Swell * 0.45f + Heads * 0.55f;
                }
            });
            float Lowest = float.MaxValue;
            float Highest = float.MinValue;
            foreach (float Height in ArrayHeight)
            {
                Lowest = MathF.Min(Lowest, Height);
                Highest = MathF.Max(Highest, Height);
            }

            for (int H = 0; H < ArrayHeight.Length; H++)
            {
                ArrayHeight[H] = (ArrayHeight[H] - Lowest) / (Highest - Lowest);
            }

            return ArrayHeight;
        }

        // Smooth, from 0 to 1, with this many hills along each side.
        static float GetSwell(float X, float Y, int Hills)
        {
            float Column = MathF.Floor(X * Hills);
            float Row = MathF.Floor(Y * Hills);
            int CellX = Convert.ToInt32(Column);
            int CellY = Convert.ToInt32(Row);
            float ShareX = MathHelper.SmoothStep(0f, 1f, X * Hills - Column);
            float ShareY = MathHelper.SmoothStep(0f, 1f, Y * Hills - Row);
            float Upper = MathHelper.Lerp(GetRandom(CellX, CellY, Hills, 0), GetRandom(CellX + 1, CellY, Hills, 0), ShareX);
            float Lower = MathHelper.Lerp(GetRandom(CellX, CellY + 1, Hills, 0), GetRandom(CellX + 1, CellY + 1, Hills, 0), ShareX);
            return MathHelper.Lerp(Upper, Lower, ShareY);
        }

        // From 0 between the heads to 1 on top of one, with this many of them along each side.
        static float GetHead(float X, float Y, int Heads)
        {
            int CellX = Convert.ToInt32(MathF.Floor(X * Heads));
            int CellY = Convert.ToInt32(MathF.Floor(Y * Heads));
            float Nearest = 2f;
            for (int OffsetY = -1; OffsetY <= 1; OffsetY++)
            {
                for (int OffsetX = -1; OffsetX <= 1; OffsetX++)
                {
                    float HeadX = CellX + OffsetX + GetRandom(CellX + OffsetX, CellY + OffsetY, Heads, 1);
                    float HeadY = CellY + OffsetY + GetRandom(CellX + OffsetX, CellY + OffsetY, Heads, 2);
                    Nearest = MathF.Min(Nearest, new Vector2(HeadX - X * Heads, HeadY - Y * Heads).LengthSquared());
                }
            }

            return MathF.Sqrt(MathF.Max(0f, 1f - Nearest));
        }

        // From 0 to 1, always the same for a cell and for those a whole square away.
        static float GetRandom(int CellX, int CellY, int Period, int Kind)
        {
            unchecked
            {
                int Hash = ((CellX + Period) % Period) * 374761393 + ((CellY + Period) % Period) * 668265263 + Period * 1442695041 + Kind * 982451653;
                Hash = (Hash ^ (Hash >> 13)) * 1274126177;
                return ((Hash ^ (Hash >> 16)) & 0xFFFF) / 65535f;
            }
        }

        // The square, then one half as wide for each level.
        static HalfSingle[][] CreateLevels(float[] ArrayHeight)
        {
            int LevelCount = Convert.ToInt32(MathF.Log2(BillowSize)) + 1;
            HalfSingle[][] ArrayLevel = new HalfSingle[LevelCount][];
            int Side = BillowSize;
            for (int L = 0; L < LevelCount; L++)
            {
                ArrayLevel[L] = new HalfSingle[Side * Side];
                for (int H = 0; H < ArrayHeight.Length; H++)
                {
                    ArrayLevel[L][H] = new HalfSingle(ArrayHeight[H]);
                }

                if (Side > 1)
                {
                    ArrayHeight = GetHalf(ArrayHeight, Side);
                    Side /= 2;
                }
            }

            return ArrayLevel;
        }

        static float[] GetHalf(float[] ArrayHeight, int Side)
        {
            int HalfSide = Side / 2;
            float[] ArrayHalf = new float[HalfSide * HalfSide];
            for (int H = 0; H < ArrayHalf.Length; H++)
            {
                int First = H / HalfSide * 2 * Side + H % HalfSide * 2;
                ArrayHalf[H] = (ArrayHeight[First] + ArrayHeight[First + 1] + ArrayHeight[First + Side] + ArrayHeight[First + Side + 1]) * 0.25f;
            }

            return ArrayHalf;
        }
    }
}
