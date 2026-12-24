using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The smoke that rises from a fish roasted in the items' menu (InitFishBoiledEffect in menu/menudraw.cpp).
    /// </summary>
    public class DarkCloud2FishSteam
    {
        private const int PuffCount = 8;
        private const float PuffSize = 32f;
        private const float RiseSpeed = 0.5f;
        private const float FadeSpeed = 2f;
        private const float SwayStep = MathHelper.Pi / 60f;
        private const float SwayWidth = 2f;
        private static readonly Rectangle PuffCell = new Rectangle(32, 0, 32, 32);

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D Sheet;
        private readonly Random SteamRandom;
        private readonly Vector2[] ArrayPlace;
        private readonly float[] ArrayAlpha;
        private readonly float[] ArraySize;
        private float Sway;
        private bool IsRising;

        public DarkCloud2FishSteam(GraphicsDevice Device, BrightSky2Interface Interface, Random SteamRandom, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.SteamRandom = SteamRandom;
            Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(DarkCloud2AquariumContent.NameFrameTextureFolder,
                DarkCloud2AquariumContent.NameFramePicture), ListLoadError);
            ArrayPlace = new Vector2[PuffCount];
            ArrayAlpha = new float[PuffCount];
            ArraySize = new float[PuffCount];
            Sway = 0f;
            IsRising = false;
        }

        private float GetRandom(float Range)
        {
            return (float)SteamRandom.NextDouble() * Range;
        }

        /// <summary>
        /// The smoke of the item whose cell is at (X, Y).
        /// </summary>
        public void Start(int X, int Y)
        {
            for (int P = 0; P < PuffCount; ++P)
            {
                ArrayPlace[P] = new Vector2(X + 24f - GetRandom(32f), Y + 18f + GetRandom(12f));
                ArrayAlpha[P] = 132f - GetRandom(24f);
                ArraySize[P] = PuffSize * (0.4f + GetRandom(0.4f));
            }

            Sway = 0f;
            IsRising = true;
        }

        public void Step()
        {
            if (!IsRising)
            {
                return;
            }

            Sway += SwayStep;
            IsRising = false;
            for (int P = 0; P < PuffCount; ++P)
            {
                ArrayPlace[P].Y -= RiseSpeed;
                ArrayAlpha[P] = Math.Max(0f, ArrayAlpha[P] - FadeSpeed);
                if (ArrayAlpha[P] > 0f)
                {
                    IsRising = true;
                }
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (!IsRising || Sheet == null)
            {
                return;
            }

            Interface.BeginMenu(g, true, Rectangle.Empty);
            for (int P = 0; P < PuffCount; ++P)
            {
                int Size = (int)ArraySize[P];
                Interface.DrawStretch(g, Sheet, (int)(ArrayPlace[P].X + SwayWidth * (float)Math.Sin(Sway)), (int)ArrayPlace[P].Y, Size, Size, PuffCell.X, PuffCell.Y,
                    PuffCell.Width, PuffCell.Height, Color.White * Math.Min(1f, ArrayAlpha[P] / CharacterModel.FullIntensity));
            }

            g.End();
        }
    }
}
