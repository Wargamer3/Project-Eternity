using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A talk balloon (ClsMes with fukidashi, the town talk's EditMes1). MakeMesTexture sizes it to its message: 5 letters of margin on each
    /// side of the widest line (14 letters wide at least; 3 and 10 in the European version) and 1.5 lines above and below. AutoSet places it in the best of nine places of the
    /// screen, the one whose middle is farthest from the speaker and the other character, and aims its tail at the speaker. Each tick it
    /// grows from its middle by 0.1 (the editor's fade_speed) until whole.
    /// Its drawing (MakeFukidashi, DrawMesWin_sub): shape 0, a fan of 14 rim points flipped across and down by the first number of
    /// MakeRandTbl(0, 4), and the tail, a triangle 16 wide at the base and 64 long, filled with the fuki256 paper tiled from the top of the
    /// drawn area; then that picture four times in black a pixel off each corner and once 5 down and right, then itself, darkened to 0x60
    /// outside the window and shaded from 0x60 at its edges to 0x80 over its middle two thirds.
    /// </summary>
    public class MessageBubble
    {
        public const int CharWidth = 0xB;
        public const int CharHeight = 0x14;
        public const float FadeSpeed = 0.1f;
        public const int AutoPlaceBest = 0;
        public const int AutoPlaceBottom = 8;
        public const int DefaultTailHalfWidth = 8;
        public const int DefaultTailLength = 0x40;

        private const int MinimumWidth = 0xCA;
        private const int MinimumHeight = 0x8A;
        private const int NarrowColumns = 4;
        private const int NarrowWidthLetters = 14;
        private const float SideMarginLetters = 5f;
        private const float TopMarginLines = 1.5f;
        private const int AreaWidth = 0x260;
        private const int AreaHeight = 0x1A0;
        private const int ScreenMargin = 0x10;
        private const int PaperTileSize = 0x80;
        private const float MirrorRange = 4f;
        private const float DimShade = 0x60 / 128f;
        private const int ShadowOffset = 5;

        /// <summary>
        /// The depths of the black rim and of the balloon, under a text at 0, for a batch that sorts what it draws.
        /// </summary>
        private const float RimDepth = 0.2f;
        private const float PaperDepth = 0.1f;

        /// <summary>
        /// Shape 0's fan: its middle, then its rim, as fractions of the balloon's size.
        /// </summary>
        private static readonly Vector2[] ArrayShapePoint = { new Vector2(0.5f, 0.5f), new Vector2(0.02f, 0.29f), new Vector2(0.22f, 0.03f),
            new Vector2(0.51f, 0.06f), new Vector2(0.73f, 0f), new Vector2(0.92f, 0.1f), new Vector2(0.98f, 0.36f), new Vector2(0.98f, 0.74f),
            new Vector2(0.9f, 0.91f), new Vector2(0.7f, 0.99f), new Vector2(0.43f, 0.91f), new Vector2(0.2f, 0.97f), new Vector2(0.03f, 0.8f),
            new Vector2(0f, 0.52f), new Vector2(0.02f, 0.29f) };

        /// <summary>
        /// The 2D pass multiplying the balloon's shades into its picture, leaving its alpha.
        /// </summary>
        private static readonly BlendState MultiplyBlend = new BlendState()
        {
            ColorSourceBlend = Blend.DestinationColor,
            ColorDestinationBlend = Blend.Zero,
            AlphaSourceBlend = Blend.Zero,
            AlphaDestinationBlend = Blend.One,
        };

        public int WinX;
        public int WinY;
        public int WinWidth;
        public int WinHeight;
        public int TextX;
        public int TextY;
        public int TextColumns;
        public int TextRows;
        public int GrowX;
        public int GrowY;
        public float Fade;
        public bool IsTailOn;
        public int TailX;
        public int TailY;
        public int TailToX;
        public int TailLength;
        public int TailHalfWidth;
        public int TailToY;
        public Point TailLeft;
        public Point TailRight;
        public Point TailTip;

        /// <summary>
        /// The window's letter size (char_width, char_height): the talk's 11 by 20, the shops' 12 by 20.
        /// </summary>
        public int LetterWidth;
        public int LetterHeight;

        /// <summary>
        /// auto_pos: 0 picks the best of the nine places (MES_POS_AUTO), 1 to 9 forces one of them (8, MES_POS_BOTTOM, the bottom middle).
        /// </summary>
        public int AutoPlace;

        /// <summary>
        /// MakeRandTbl(0, 4)'s first number: 1 and 3 flip the shape across, 2 and 3 down.
        /// </summary>
        public int Mirror;
        private readonly Random Randomizer;
        private RenderTarget2D BubbleTarget;
        private BasicEffect BubbleEffect;

        public MessageBubble(Random Randomizer)
        {
            this.Randomizer = Randomizer;
            WinX = 0;
            WinY = 0;
            WinWidth = 0;
            WinHeight = 0;
            TextX = 0x64;
            TextY = 0x32;
            TextColumns = 0;
            TextRows = 0;
            GrowX = 0x140;
            GrowY = 0xE0;
            Fade = 0f;
            IsTailOn = true;
            TailX = 0x12C;
            TailY = 0xC8;
            TailToX = 0x140;
            TailLength = DefaultTailLength;
            TailHalfWidth = DefaultTailHalfWidth;
            TailToY = 0xC8;
            TailLeft = Point.Zero;
            TailRight = Point.Zero;
            TailTip = Point.Zero;
            Mirror = 0;
            LetterWidth = CharWidth;
            LetterHeight = CharHeight;
            AutoPlace = AutoPlaceBest;
            BubbleTarget = null;
            BubbleEffect = null;
        }

        /// <summary>
        /// Whether the balloon has grown whole: its text shows only then.
        /// </summary>
        public bool IsGrown
        {
            get
            {
                return Fade >= 1f;
            }
        }

        public bool HasContent
        {
            get
            {
                return BubbleTarget != null;
            }
        }

        public void LoadContent(GraphicsDevice Device)
        {
            BubbleTarget = new RenderTarget2D(Device, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight);
            BubbleEffect = new BasicEffect(Device);
            BubbleEffect.World = Matrix.Identity;
            BubbleEffect.View = Matrix.Identity;
            BubbleEffect.Projection = Matrix.CreateOrthographicOffCenter(0f, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, 0f, 0f, 1f);
        }

        /// <summary>
        /// MakeMesWin and MakeMesTexture: a new message, Columns letters on its widest line and Rows lines on its longest page, starts growing
        /// from nothing with a new turn of its shape.
        /// </summary>
        public void Open(int Columns, int Rows)
        {
            Fade = 0f;
            TextColumns = Columns;
            TextRows = Rows;
            if (TextColumns < NarrowColumns)
            {
                WinWidth = LetterWidth * NarrowWidthLetters;
            }
            else
            {
                WinWidth = LetterWidth * (int)(SideMarginLetters + (SideMarginLetters + TextColumns));
            }

            WinHeight = LetterHeight * (int)(TopMarginLines + (TopMarginLines + TextRows));
            WinX = TextX - (int)(SideMarginLetters * LetterWidth);
            WinY = TextY - (int)(TopMarginLines * LetterHeight);
            Mirror = (int)(Randomizer.NextDouble() * MirrorRange);
        }

        /// <summary>
        /// ClsMes::Step: the balloon grows, and its tail turns toward the speaker.
        /// </summary>
        public void Step()
        {
            Fade = Math.Min(Fade + FadeSpeed, 1f);
            PointTail();
        }

        /// <summary>
        /// The tail's corners, from its base toward the speaker.
        /// </summary>
        public void PointTail()
        {
            if (!IsTailOn)
            {
                return;
            }

            float Angle = (float)Math.Atan2(TailToX - TailX, TailToY - TailY);
            TailLeft = RollPoint(TailX, TailY, TailX - TailHalfWidth, TailY, Angle);
            TailRight = RollPoint(TailX, TailY, TailX + TailHalfWidth, TailY, Angle);
            float DeltaX = TailToX - TailX;
            float DeltaY = TailToY - TailY;
            float Length = (float)Math.Sqrt(DeltaX * DeltaX + DeltaY * DeltaY);
            if (Length <= 0f)
            {
                TailTip = new Point(TailX, TailY);
                return;
            }

            TailTip = new Point((int)(TailLength * DeltaX / Length) + TailX, (int)(TailLength * DeltaY / Length) + TailY);
        }

        /// <summary>
        /// RollPos: a point turned about a centre, the screen's y pointing down.
        /// </summary>
        private static Point RollPoint(float CenterX, float CenterY, float X, float Y, float Angle)
        {
            float Cos = (float)Math.Cos(Angle);
            float Sin = (float)Math.Sin(Angle);
            return new Point((int)(CenterX + ((X - CenterX) * Cos - (Y - CenterY) * Sin)), (int)(CenterY - ((X - CenterX) * Sin + (Y - CenterY) * Cos)));
        }

        /// <summary>
        /// ClsMes::AutoSet: the nine places of a 0x260 by 0x1A0 area, edge ones 16 larger; the one whose middle is farthest from the nearer of
        /// the speaker and the other character (both on the screen), the text 5 letters and 1.5 lines in, and the tail's base on the window
        /// toward the speaker, within its middle half.
        /// </summary>
        public void AutoSet(int SpeakerX, int SpeakerY, int OtherX, int OtherY)
        {
            int Width = Math.Max(MinimumWidth, WinWidth);
            int Height = Math.Max(MinimumHeight, WinHeight);
            int BestColumn = 0;
            int BestRow = 0;
            float BestClearance = 0f;
            for (int R = 0; R < 3 && AutoPlace == AutoPlaceBest; ++R)
            {
                for (int C = 0; C < 3; ++C)
                {
                    Rectangle Place = GetPlace(C, R, Width, Height);

                    // Retail marks the places over a character with -1, then overwrites the mark with the distance.
                    float Clearance = Math.Min(GetDistance(Place, SpeakerX, SpeakerY), GetDistance(Place, OtherX, OtherY));
                    if (Clearance >= 0f && BestClearance < Clearance)
                    {
                        BestColumn = C;
                        BestRow = R;
                        BestClearance = Clearance;
                    }
                }
            }

            if (AutoPlace != AutoPlaceBest)
            {
                BestColumn = (AutoPlace - 1) % 3;
                BestRow = (AutoPlace - 1) / 3;
            }

            Rectangle Best = GetPlace(BestColumn, BestRow, Width, Height);
            WinX = Best.X;
            WinY = Best.Y;
            if (WinWidth < MinimumWidth)
            {
                WinX += (MinimumWidth - WinWidth) >> 1;
            }

            if (WinHeight < MinimumHeight)
            {
                WinY += (MinimumHeight - WinHeight) >> 1;
            }

            if (BestColumn == 0)
            {
                WinX += ScreenMargin;
            }

            if (BestRow == 0)
            {
                WinY += ScreenMargin;
            }

            TextX = WinX + (int)(SideMarginLetters * LetterWidth);
            TextY = WinY + (int)(TopMarginLines * LetterHeight);
            if (IsTailOn)
            {
                TailToX = SpeakerX;
                TailToY = SpeakerY;
            }

            GrowX = WinX + (WinWidth >> 1);
            GrowY = WinY + (WinHeight >> 1);
            if (IsTailOn)
            {
                TailX = Math.Min(Math.Max(TailToX, WinX + (WinWidth >> 2)), WinX + (WinWidth * 3 >> 2));
                TailY = Math.Min(Math.Max(TailToY, WinY + (WinHeight >> 2)), WinY + (WinHeight * 3 >> 2));
            }
        }

        private static Rectangle GetPlace(int Column, int Row, int Width, int Height)
        {
            int X = 0;
            if (Column > 0)
            {
                X = (Column * (AreaWidth - Width) >> 1) + ScreenMargin;
            }

            int Y = 0;
            if (Row > 0)
            {
                Y = (Row * (AreaHeight - Height) >> 1) + ScreenMargin;
            }

            int PlaceWidth = Width;
            if (Column != 1)
            {
                PlaceWidth += ScreenMargin;
            }

            int PlaceHeight = Height;
            if (Row != 1)
            {
                PlaceHeight += ScreenMargin;
            }

            return new Rectangle(X, Y, PlaceWidth, PlaceHeight);
        }

        /// <summary>
        /// GetDisPosToRect: from a point to the place's middle.
        /// </summary>
        private static float GetDistance(Rectangle Place, int X, int Y)
        {
            float DeltaX = Place.X + (Place.Width >> 1) - X;
            float DeltaY = Place.Y + (Place.Height >> 1) - Y;
            return (float)Math.Sqrt(DeltaX * DeltaX + DeltaY * DeltaY);
        }

        private static int Lerp(int From, int To, float Amount)
        {
            return (int)(From + (To - From) * Amount);
        }

        /// <summary>
        /// MakeFukidashi into the balloon's own picture: the fan and the tail, grown from the middle, filled with the paper; then the shades
        /// multiplied in. Done before the 2D pass, which Draw then belongs to.
        /// </summary>
        public void Render(GraphicsDevice Device, Texture2D Paper)
        {
            if (BubbleTarget == null || Paper == null)
            {
                return;
            }

            int GrownWidth = (int)(WinWidth * Fade);
            int GrownHeight = (int)(WinHeight * Fade);
            int BaseX = Lerp(GrowX, WinX, Fade);
            int BaseY = Lerp(GrowY, WinY, Fade);
            int Top = Math.Min(WinY, GrowY);
            if (IsTailOn)
            {
                Top = Math.Min(Top, Math.Min(TailLeft.Y, Math.Min(TailRight.Y, TailTip.Y)));
            }

            int TriangleCount = ArrayShapePoint.Length - 2;
            if (IsTailOn)
            {
                ++TriangleCount;
            }

            VertexPositionColorTexture[] ArrayVertex = new VertexPositionColorTexture[TriangleCount * 3];
            Vector2 Middle = GetShapePoint(0, BaseX, BaseY, GrownWidth, GrownHeight);
            for (int P = 1; P < ArrayShapePoint.Length - 1; ++P)
            {
                int V = (P - 1) * 3;
                ArrayVertex[V] = GetPaperVertex(Middle, Top);
                ArrayVertex[V + 1] = GetPaperVertex(GetShapePoint(P, BaseX, BaseY, GrownWidth, GrownHeight), Top);
                ArrayVertex[V + 2] = GetPaperVertex(GetShapePoint(P + 1, BaseX, BaseY, GrownWidth, GrownHeight), Top);
            }

            if (IsTailOn)
            {
                int V = (ArrayShapePoint.Length - 2) * 3;
                ArrayVertex[V] = GetPaperVertex(new Vector2(Lerp(GrowX, TailTip.X, Fade), Lerp(GrowY, TailTip.Y, Fade)), Top);
                ArrayVertex[V + 1] = GetPaperVertex(new Vector2(Lerp(GrowX, TailLeft.X, Fade), Lerp(GrowY, TailLeft.Y, Fade)), Top);
                ArrayVertex[V + 2] = GetPaperVertex(new Vector2(Lerp(GrowX, TailRight.X, Fade), Lerp(GrowY, TailRight.Y, Fade)), Top);
            }

            RenderTargetBinding[] ArrayOldTarget = Device.GetRenderTargets();
            BlendState OldBlend = Device.BlendState;
            DepthStencilState OldDepth = Device.DepthStencilState;
            RasterizerState OldRasterizer = Device.RasterizerState;
            SamplerState OldSampler = Device.SamplerStates[0];
            Device.SetRenderTarget(BubbleTarget);
            Device.Clear(Color.Transparent);
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.BlendState = BlendState.Opaque;
            Device.SamplerStates[0] = SamplerState.LinearWrap;
            BubbleEffect.TextureEnabled = true;
            BubbleEffect.VertexColorEnabled = true;
            BubbleEffect.Texture = Paper;
            foreach (EffectPass ActivePass in BubbleEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, TriangleCount);
            }

            DrawShades(Device);
            Device.SetRenderTargets(ArrayOldTarget);
            Device.BlendState = OldBlend;
            Device.DepthStencilState = OldDepth;
            Device.RasterizerState = OldRasterizer;
            Device.SamplerStates[0] = OldSampler;
        }

        private Vector2 GetShapePoint(int Index, int BaseX, int BaseY, int GrownWidth, int GrownHeight)
        {
            float PointX = ArrayShapePoint[Index].X;
            float PointY = ArrayShapePoint[Index].Y;
            if (Mirror % 2 != 0)
            {
                PointX = 1f - PointX;
            }

            if (Mirror > 1)
            {
                PointY = 1f - PointY;
            }

            return new Vector2(BaseX + (int)(GrownWidth * PointX), BaseY + (int)(GrownHeight * PointY));
        }

        /// <summary>
        /// A point of the balloon on the screen, the paper's 128 texel tiles starting at the drawn area's top.
        /// </summary>
        private static VertexPositionColorTexture GetPaperVertex(Vector2 Position, int Top)
        {
            return new VertexPositionColorTexture(new Vector3(Position, 0f), Color.White,
                new Vector2(Position.X / PaperTileSize, (Position.Y - Top) / PaperTileSize));
        }

        /// <summary>
        /// DrawMesWin_sub's frame pass as shades: 0x60 over everything, the window's nine pieces from 0x60 at its rim to 0x80 over its middle
        /// two thirds, all grown with the balloon.
        /// </summary>
        private void DrawShades(GraphicsDevice Device)
        {
            int OuterX = Lerp(GrowX, WinX, Fade);
            int OuterY = Lerp(GrowY, WinY, Fade);
            int OuterWidth = (int)(WinWidth * Fade);
            int OuterHeight = (int)(WinHeight * Fade);
            int CoreX = (int)(GrowX + (WinX + WinWidth / 6f - GrowX) * Fade);
            int CoreY = (int)(GrowY + (WinY + WinHeight / 6f - GrowY) * Fade);
            int CoreWidth = (int)(2f * WinWidth / 3f * Fade);
            int CoreHeight = (int)(2f * WinHeight / 3f * Fade);
            int[] ArrayX = { 0, OuterX, CoreX, CoreX + CoreWidth, OuterX + OuterWidth, BrightSkyInterface.ScreenWidth };
            int[] ArrayY = { 0, OuterY, CoreY, CoreY + CoreHeight, OuterY + OuterHeight, BrightSkyInterface.ScreenHeight };
            VertexPositionColor[] ArrayVertex = new VertexPositionColor[5 * 5 * 6];
            int V = 0;
            for (int R = 0; R < 5; ++R)
            {
                for (int C = 0; C < 5; ++C)
                {
                    Vector3 TopLeft = new Vector3(ArrayX[C], ArrayY[R], 0f);
                    Vector3 TopRight = new Vector3(ArrayX[C + 1], ArrayY[R], 0f);
                    Vector3 BottomLeft = new Vector3(ArrayX[C], ArrayY[R + 1], 0f);
                    Vector3 BottomRight = new Vector3(ArrayX[C + 1], ArrayY[R + 1], 0f);
                    ArrayVertex[V++] = new VertexPositionColor(TopLeft, GetShade(C, R));
                    ArrayVertex[V++] = new VertexPositionColor(TopRight, GetShade(C + 1, R));
                    ArrayVertex[V++] = new VertexPositionColor(BottomLeft, GetShade(C, R + 1));
                    ArrayVertex[V++] = new VertexPositionColor(TopRight, GetShade(C + 1, R));
                    ArrayVertex[V++] = new VertexPositionColor(BottomRight, GetShade(C + 1, R + 1));
                    ArrayVertex[V++] = new VertexPositionColor(BottomLeft, GetShade(C, R + 1));
                }
            }

            Device.BlendState = MultiplyBlend;
            BubbleEffect.TextureEnabled = false;
            BubbleEffect.VertexColorEnabled = true;
            foreach (EffectPass ActivePass in BubbleEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length / 3);
            }
        }

        /// <summary>
        /// The shade at a corner of the 6 by 6 grid lines: bright on the core's four corners only.
        /// </summary>
        private static Color GetShade(int Column, int Row)
        {
            if (Column >= 2 && Column <= 3 && Row >= 2 && Row <= 3)
            {
                return Color.White;
            }

            return new Color(DimShade, DimShade, DimShade, 1f);
        }

        /// <summary>
        /// DrawMesWin's balloon: its picture black a pixel off each corner and 5 down and right, then itself.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (BubbleTarget == null)
            {
                return;
            }

            DrawPicture(g, new Vector2(-1f, -1f), Color.Black, RimDepth);
            DrawPicture(g, new Vector2(1f, -1f), Color.Black, RimDepth);
            DrawPicture(g, new Vector2(-1f, 1f), Color.Black, RimDepth);
            DrawPicture(g, new Vector2(1f, 1f), Color.Black, RimDepth);
            DrawPicture(g, new Vector2(ShadowOffset, ShadowOffset), Color.Black, RimDepth);
            DrawPicture(g, Vector2.Zero, Color.White, PaperDepth);
        }

        private void DrawPicture(CustomSpriteBatch g, Vector2 Position, Color PictureColor, float Depth)
        {
            g.Draw(BubbleTarget, Position, null, PictureColor, 0f, Vector2.Zero, 1f, SpriteEffects.None, Depth);
        }
    }
}
