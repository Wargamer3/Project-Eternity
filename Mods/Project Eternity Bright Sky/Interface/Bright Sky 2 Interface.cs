using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Dark Cloud 2's HUD pictures and the ways its CPreSprite calls draw them on the game's 512 by 480 screen (MG_SCREEN_MODE_512X480), which
    /// the sprite batch stretches over the whole view. Colours follow the PS2 scale, where 0x80 is full brightness and full opacity.
    /// </summary>
    public class BrightSky2Interface
    {
        public const int ScreenWidth = 512;
        public const int ScreenHeight = 480;
        public const int MenuHeight = 416;

        /// <summary>
        /// What a projection of 1 shows of the world a unit away: the game draws its models on 512 by 416 pixels, 7 / 6 as high as they are wide.
        /// </summary>
        public const float ModelFrameWidth = 512f;
        public const float ModelFrameHeight = 416f * 6f / 7f;
        public const int IconSize = 32;
        public const int IconsPerRow = 8;
        public const int ItemIconWidth = 32;
        public const int ItemIconHeight = 40;

        /// <summary>
        /// The icon cells are copied into icon_dmy1 and icon_dmy2 and drawn from there 31 texels wide and high (SetIStretch ..., 31, 31).
        /// </summary>
        public const int IconSourceSize = 31;

        public readonly Texture2D FrameSheet;
        public readonly Texture2D StatusIconSheet;
        public readonly Texture2D ItemIconSheet;
        public readonly Texture2D WeaponIconSheet;
        public readonly Texture2D PixelTexture;
        public readonly MessageFont Font;

        private readonly RasterizerState ScissorState;

        /// <summary>
        /// Loads every sheet the import wrote. A missing sheet is added to ListLoadError.
        /// </summary>
        public BrightSky2Interface(GraphicsDevice Device, List<string> ListLoadError)
        {
            FrameSheet = LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, BrightSky2Content.FramePicture), ListLoadError);
            StatusIconSheet = LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, BrightSky2Content.StatusIconPicture),
                ListLoadError);
            ItemIconSheet = LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, BrightSky2Content.ItemIconPicture),
                ListLoadError);
            WeaponIconSheet = LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, BrightSky2Content.WeaponIconPicture),
                ListLoadError);
            PixelTexture = new Texture2D(Device, 1, 1);
            PixelTexture.SetData(new Color[] { Color.White });
            Font = new MessageFont(Device, ListLoadError);
            ScissorState = new RasterizerState();
            ScissorState.CullMode = CullMode.None;
            ScissorState.ScissorTestEnable = true;
        }

        /// <summary>
        /// A picture the import wrote, premultiplied by its alpha as the sprite batch blends, or null (added to ListLoadError) when missing.
        /// </summary>
        public static Texture2D LoadSheet(GraphicsDevice Device, string SheetPath, List<string> ListLoadError)
        {
            if (!File.Exists(SheetPath))
            {
                ListLoadError.Add("Missing " + SheetPath);
                return null;
            }

            FileStream SheetStream = new FileStream(SheetPath, FileMode.Open, FileAccess.Read);
            Texture2D Sheet = Texture2D.FromStream(Device, SheetStream);
            SheetStream.Close();

            Color[] ArrayTexel = new Color[Sheet.Width * Sheet.Height];
            Sheet.GetData(ArrayTexel);
            for (int T = 0; T < ArrayTexel.Length; ++T)
            {
                ArrayTexel[T] = Color.FromNonPremultiplied(ArrayTexel[T].R, ArrayTexel[T].G, ArrayTexel[T].B, ArrayTexel[T].A);
            }

            Sheet.SetData(ArrayTexel);
            return Sheet;
        }

        /// <summary>
        /// The game's 512 by 480 screen stretched over the view.
        /// </summary>
        public static Matrix GetScreenMatrix(Viewport View)
        {
            return Matrix.CreateScale(View.Width / (float)ScreenWidth, View.Height / (float)ScreenHeight, 1f);
        }

        /// <summary>
        /// The menus' 512 by 416 space (the menu scripts' places, MenuMainFrame's 480 / 416 stretch) over the view.
        /// </summary>
        public static Matrix GetMenuMatrix(Viewport View)
        {
            return Matrix.CreateScale(View.Width / (float)ScreenWidth, View.Height / (float)MenuHeight, 1f);
        }

        /// <summary>
        /// Starts a batch in the menus' space, cut to ClipRectangle of that space when it is not empty.
        /// </summary>
        public void BeginMenu(CustomSpriteBatch g, bool IsAdditive, Rectangle ClipRectangle)
        {
            Viewport View = g.GraphicsDevice.Viewport;
            BlendState Blend = BlendState.AlphaBlend;
            if (IsAdditive)
            {
                Blend = BlendState.Additive;
            }

            if (ClipRectangle == Rectangle.Empty)
            {
                g.Begin(SpriteSortMode.Deferred, Blend, SamplerState.PointClamp, null, null, null, GetMenuMatrix(View));
                return;
            }

            float ScaleX = View.Width / (float)ScreenWidth;
            float ScaleY = View.Height / (float)MenuHeight;
            Rectangle Scissor = new Rectangle(View.X + (int)(ClipRectangle.X * ScaleX), View.Y + (int)(ClipRectangle.Y * ScaleY),
                (int)Math.Ceiling(ClipRectangle.Width * ScaleX), (int)Math.Ceiling(ClipRectangle.Height * ScaleY));
            g.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(Scissor, View.Bounds);
            g.Begin(SpriteSortMode.Deferred, Blend, SamplerState.PointClamp, null, ScissorState, null, GetMenuMatrix(View));
        }

        /// <summary>
        /// A point of the world on the game's screen (mgTransWorldScreen); Z at 1 or more is behind the camera.
        /// </summary>
        public static Vector3 ProjectToScreen(Vector3 World, Matrix View, Matrix Projection)
        {
            Viewport ScreenViewport = new Viewport(0, 0, ScreenWidth, ScreenHeight);
            return ScreenViewport.Project(World, Projection, View, Matrix.Identity);
        }

        /// <summary>
        /// Starts a batch on the game's screen: point sampled (Bilinear(0)), blended normally or added (MG_ALPHA_BLEND_ADD).
        /// </summary>
        public void Begin(CustomSpriteBatch g, bool IsAdditive)
        {
            BlendState Blend = BlendState.AlphaBlend;
            if (IsAdditive)
            {
                Blend = BlendState.Additive;
            }

            g.Begin(SpriteSortMode.Deferred, Blend, SamplerState.PointClamp, null, null, null, GetScreenMatrix(g.GraphicsDevice.Viewport));
        }

        /// <summary>
        /// Starts a batch that only draws inside the screen rectangle (SetScirror).
        /// </summary>
        public void BeginClipped(CustomSpriteBatch g, Rectangle ScreenRectangle)
        {
            Viewport View = g.GraphicsDevice.Viewport;
            float ScaleX = View.Width / (float)ScreenWidth;
            float ScaleY = View.Height / (float)ScreenHeight;
            g.GraphicsDevice.ScissorRectangle = new Rectangle(View.X + (int)(ScreenRectangle.X * ScaleX), View.Y + (int)(ScreenRectangle.Y * ScaleY),
                (int)Math.Ceiling(ScreenRectangle.Width * ScaleX), (int)Math.Ceiling(ScreenRectangle.Height * ScaleY));
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, ScissorState, null, GetScreenMatrix(View));
        }

        /// <summary>
        /// SetIRect: the texel rectangle U, V, Width, Height at X, Y at its own size.
        /// </summary>
        public void DrawRect(CustomSpriteBatch g, Texture2D Sheet, int X, int Y, int Width, int Height, int U, int V, Color SpriteColor)
        {
            if (Sheet == null)
            {
                return;
            }

            g.Draw(Sheet, new Rectangle(X, Y, Width, Height), new Rectangle(U, V, Width, Height), SpriteColor);
        }

        /// <summary>
        /// SetIStretch: the texel rectangle U, V, TextureWidth, TextureHeight stretched over X, Y, Width, Height.
        /// </summary>
        public void DrawStretch(CustomSpriteBatch g, Texture2D Sheet, int X, int Y, int Width, int Height, int U, int V, int TextureWidth, int TextureHeight,
            Color SpriteColor)
        {
            if (Sheet == null)
            {
                return;
            }

            g.Draw(Sheet, new Rectangle(X, Y, Width, Height), new Rectangle(U, V, TextureWidth, TextureHeight), SpriteColor);
        }

        /// <summary>
        /// A texel rectangle turned by Angle around the screen point Center and flipped left to right, the shape the game's rotated
        /// triangle strips take (corner = (p sin a - q cos a, q sin a + p cos a) with q along the picture's width).
        /// </summary>
        public void DrawTurned(CustomSpriteBatch g, Texture2D Sheet, Vector2 Center, float Width, float Height, Rectangle Source, float Angle, Color SpriteColor)
        {
            if (Sheet == null)
            {
                return;
            }

            Vector2 Scale = new Vector2(Width / Source.Width, Height / Source.Height);
            Vector2 Origin = new Vector2(Source.Width * 0.5f, Source.Height * 0.5f);
            g.Draw(Sheet, Center, Source, SpriteColor, -Angle, Origin, Scale, SpriteEffects.FlipHorizontally, 0f);
        }

        /// <summary>
        /// PrintV: Value in DigitCount digits of the cell row U, V (DigitWidth by DigitHeight, drawn one texel taller), leading zeros left out
        /// and, when right aligned, their places kept.
        /// </summary>
        public void DrawNumber(CustomSpriteBatch g, Texture2D Sheet, int X, int Y, int Value, int U, int V, int DigitWidth, int DigitHeight, int DigitCount,
            bool IsRightAligned, int Spacing, Color DigitColor)
        {
            int[] ArrayDigit = new int[DigitCount];
            int Divisor = 1;
            for (int D = 0; D < DigitCount - 1; ++D)
            {
                Divisor *= 10;
            }

            int RemainingValue = Value;
            for (int D = DigitCount - 1; D >= 0; --D)
            {
                int Digit = RemainingValue / Divisor;
                ArrayDigit[D] = Digit;
                RemainingValue -= Digit * Divisor;
                Divisor /= 10;
            }

            int Shown = DigitCount;
            for (int D = DigitCount - 1; D > 0; --D)
            {
                if (ArrayDigit[D] != 0)
                {
                    break;
                }

                --Shown;
            }

            if (Spacing < 0)
            {
                Spacing = DigitWidth;
            }

            if (IsRightAligned)
            {
                X += Spacing * (DigitCount - Shown);
            }

            for (int D = Shown - 1; D >= 0; --D)
            {
                DrawRect(g, Sheet, X, Y, DigitWidth, DigitHeight + 1, U + DigitWidth * ArrayDigit[D], V, DigitColor);
                X += Spacing;
            }
        }

        /// <summary>
        /// A textured gauge strip as the game's four-vertex triangle strip: its top edge from TopLeft to TopRight, its bottom edge from BottomLeft to
        /// BottomRight, Height rows high, each row taking the next row of the 8 texel wide strip at U, V (TextureHeight rows stretched over Height).
        /// </summary>
        public void DrawGaugeStrip(CustomSpriteBatch g, Texture2D Sheet, int Y, int Height, int TopLeft, int TopRight, int BottomLeft, int BottomRight, int U, int V,
            int TextureHeight, Color StripColor)
        {
            if (Sheet == null || Height <= 0)
            {
                return;
            }

            for (int R = 0; R < Height; ++R)
            {
                float Ratio = (R + 0.5f) / Height;
                int Left = (int)Math.Round(MathHelper.Lerp(TopLeft, BottomLeft, Ratio));
                int Right = (int)Math.Round(MathHelper.Lerp(TopRight, BottomRight, Ratio));
                if (Right <= Left)
                {
                    continue;
                }

                int TextureRow = (int)(Ratio * TextureHeight);
                g.Draw(Sheet, new Rectangle(Left, Y + R, Right - Left, 1), new Rectangle(U, V + TextureRow, 8, 1), StripColor);
            }
        }

        /// <summary>
        /// An untextured gouraud strip (Shading(1), TextureMapEnable(0)): Left to Right, its colour going from LeftColor to RightColor.
        /// </summary>
        public void DrawGradient(CustomSpriteBatch g, int Left, int Top, int Right, int Bottom, Color LeftColor, Color RightColor)
        {
            int Width = Right - Left;
            if (Width <= 0 || Bottom <= Top)
            {
                return;
            }

            for (int C = 0; C < Width; ++C)
            {
                float Ratio = 0f;
                if (Width > 1)
                {
                    Ratio = C / (float)(Width - 1);
                }

                g.Draw(PixelTexture, new Rectangle(Left + C, Top, 1, Bottom - Top), Color.Lerp(LeftColor, RightColor, Ratio));
            }
        }

        public void FillBox(CustomSpriteBatch g, int Left, int Top, int Right, int Bottom, Color BoxColor)
        {
            if (Right <= Left || Bottom <= Top)
            {
                return;
            }

            g.Draw(PixelTexture, new Rectangle(Left, Top, Right - Left, Bottom - Top), BoxColor);
        }

        /// <summary>
        /// An item's icon at X, Y, 32 wide and 40 high, from the sheet its icon_texture_no names: 0 for the weapons', 1 for the items'.
        /// </summary>
        public void DrawItemIcon(CustomSpriteBatch g, DarkCloud2ItemInfo Info, int X, int Y, Color IconColor)
        {
            if (Info == null || Info.IconNumber < 0)
            {
                return;
            }

            Texture2D IconSheet = ItemIconSheet;
            if (Info.IconTexture == 0)
            {
                IconSheet = WeaponIconSheet;
            }

            g.Draw(IconSheet, new Rectangle(X, Y, ItemIconWidth, ItemIconHeight), GetIconCell(Info.IconNumber), IconColor);
        }

        /// <summary>
        /// The 32 by 32 cell of an icon sheet (8 cells to a row), as CopyActiveIconTexture copies it.
        /// </summary>
        public static Rectangle GetIconCell(int IconIndex)
        {
            return new Rectangle((IconIndex % IconsPerRow) * IconSize, (IconIndex / IconsPerRow) * IconSize, IconSourceSize, IconSourceSize);
        }
    }
}
