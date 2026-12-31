using System;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The earth of the trails and of the places of an open floor as a texture, for the grass to give way to it: the same as the looks of the meadow zones, much finer.
    public sealed class LandLook
    {
        // How many units a texel covers.
        const float Texel = 0.5f * PracticeMath.UnitsPerMeter;
        // Half of a color channel stands for the common grass.
        const int CommonTint = 128;
        const float FullShare = 255f;

        readonly Color[] ArrayLook;
        readonly int Width;
        readonly int Height;
        readonly Vector4 Frame;
        // Made by the first frame that shows the land.
        Texture2D LookTexture;

        public LandLook(DungeonFloor Floor, FloorLand Ground, Vector2 FloorOrigin)
        {
            Width = Convert.ToInt32(Floor.Width * DungeonKit.CellSize / Texel);
            Height = Convert.ToInt32(Floor.Height * DungeonKit.CellSize / Texel);
            ArrayLook = new Color[Width * Height];
            Frame = new Vector4(FloorOrigin.X, FloorOrigin.Y, 1f / (Width * Texel), 1f / (Height * Texel));
            Parallel.For(0, Height, delegate (int Row)
            {
                for (int C = 0; C < Width; C++)
                {
                    float BareShare = 0f;
                    // Past the floor, the ground takes the color of its sides.
                    if (Row > 0 && C > 0 && Row < Height - 1 && C < Width - 1)
                    {
                        BareShare = Ground.GetBareShare((C + 0.5f) * Texel, (Row + 0.5f) * Texel);
                    }

                    ArrayLook[Row * Width + C] = new Color(CommonTint, CommonTint, CommonTint, Convert.ToInt32(BareShare * FullShare));
                }
            });
        }

        // A ground position maps to its texture coordinate as (position - LookFrame.xy) * LookFrame.zw.
        public Texture2D GetTexture(GraphicsDevice Device, out Vector4 LookFrame)
        {
            if (LookTexture == null || LookTexture.GraphicsDevice != Device)
            {
                Release();
                LookTexture = new Texture2D(Device, Width, Height, false, SurfaceFormat.Color);
                LookTexture.SetData(ArrayLook);
            }

            LookFrame = Frame;
            return LookTexture;
        }

        public void Release()
        {
            if (LookTexture != null)
            {
                LookTexture.Dispose();
                LookTexture = null;
            }
        }
    }
}
