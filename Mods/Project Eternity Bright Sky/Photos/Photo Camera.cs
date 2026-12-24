using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Max's camera at his eye (InitEyeCamera, photo.cpp): the player looks round, zooms and takes the picture. The game goes on around it. The screen
    /// takes the picture itself when IsPictureNeeded says so.
    /// </summary>
    public class PhotoCamera
    {
        private enum Steps { Closed, LookRound, Aim, Shutter, AfterShot }

        /// <summary>
        /// The photo menu the player asks for while aiming.
        /// </summary>
        public bool IsMenuAsked;

        private const float EyeHeight = 28f;
        private const float LookSpeed = 0.04f;
        private const float MinimumTilt = -1f;
        private const float MaximumTilt = 0.65f;
        private const float ZoomSpeed = 10f;
        private const float MaximumZoom = 200f;
        private const int AfterShotTicks = 8;
        private const int ShownPhotoTicks = 120;
        private const int ShownPhotoFadeTicks = 30;
        private const int ShownPhotoFadeRate = 5;
        private const int TitleTicks = 90;
        private const int LevelTicks = 60;
        private const int FullAlpha = 128;

        /// <summary>
        /// The picture's marks, corners and shutter on the game's 512 by 416 screen.
        /// </summary>
        private const int CenterX = BrightSky2Interface.ScreenWidth / 2;
        private const int CenterY = BrightSky2Interface.MenuHeight / 2;
        private const int MarkSize = 0x40;
        private const int CornerX = 0xD4;
        private const int CornerY = 0xC4;
        private const int FrameWidth = 16;
        private const int CornerReach = 48;
        private const float CornerRadius = 33f;
        private const int CornerSteps = 8;
        private const int BladeCount = 12;
        private const float BladeSteps = 4f;
        private const float BladeLength = 1.1f;

        private static readonly Rectangle PreviewPlace = new Rectangle(20, 290, 96, 76);
        private static readonly Color BladeEdgeColor = new Color(64, 64, 64, 128);

        private readonly GraphicsDevice Device;
        private readonly BrightSky2Interface Interface;
        private readonly Texture2D MarkPicture;
        private readonly BasicEffect ShapeEffect;
        private readonly List<VertexPositionColor> ListTriangle;
        private readonly List<VertexPositionColor> ListLine;

        private Steps Step;
        private float Turn;
        private float Tilt;
        private float Zoom;
        private Photo ShownPhoto;
        private int ShownPhotoTicksLeft;
        private int AfterShotTicksLeft;
        private string Title;
        private int TitleTicksLeft;
        private int LevelTicksLeft;

        public Vector3 Position;

        public bool IsOpen
        {
            get
            {
                return Step != Steps.Closed;
            }
        }

        /// <summary>
        /// The eye alone, without Max's camera (R2).
        /// </summary>
        public bool IsLookingRound
        {
            get
            {
                return Step == Steps.LookRound;
            }
        }

        public bool IsPictureNeeded
        {
            get
            {
                return Step == Steps.Shutter;
            }
        }

        /// <summary>
        /// The game's projection with the zoom.
        /// </summary>
        public float ProjectionScale
        {
            get
            {
                return GridFloorCamera.ProjectionScale + Zoom;
            }
        }

        public PhotoCamera(GraphicsDevice Device, BrightSky2Interface Interface, List<string> ListLoadError)
        {
            this.Device = Device;
            this.Interface = Interface;
            MarkPicture = BrightSky2Interface.LoadSheet(Device,
                BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, BrightSky2Content.CameraViewPicture), ListLoadError);
            ShapeEffect = new BasicEffect(Device);
            ShapeEffect.VertexColorEnabled = true;
            ShapeEffect.Projection = Matrix.CreateOrthographicOffCenter(0f, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, 0f, -1f, 1f);
            ListTriangle = new List<VertexPositionColor>();
            ListLine = new List<VertexPositionColor>();
            Close();
        }

        /// <summary>
        /// The camera goes up to Max's eye, looking where he does.
        /// </summary>
        public void Open(float Facing)
        {
            LookRound(Facing);
            Step = Steps.Aim;
        }

        /// <summary>
        /// Anyone's eye, with nothing in the hands.
        /// </summary>
        public void LookRound(float Facing)
        {
            Step = Steps.LookRound;
            Turn = Facing;
            Tilt = 0f;
            Zoom = 0f;
            Title = string.Empty;
            ShownPhoto = null;
            ShownPhotoTicksLeft = 0;
            AfterShotTicksLeft = 0;
            TitleTicksLeft = 0;
            LevelTicksLeft = 0;
            IsMenuAsked = false;
        }

        public void Close()
        {
            Step = Steps.Closed;
            Title = string.Empty;
            ShownPhoto = null;
            IsMenuAsked = false;
        }

        public Vector3 GetDirection()
        {
            float Level = (float)Math.Cos(Tilt);
            return new Vector3((float)Math.Sin(Turn) * Level, -(float)Math.Sin(Tilt), (float)Math.Cos(Turn) * Level);
        }

        /// <summary>
        /// One tick of the eye: the sticks go from -1 to 1, right and down being positive. As in the game's Options, the stick pushed up looks down
        /// unless it is reversed.
        /// </summary>
        public void Look(Vector3 PlayerPosition, float StickX, float StickY, bool IsPitchReversed, float ZoomStick)
        {
            float TiltStick = -StickY;
            if (IsPitchReversed)
            {
                TiltStick = StickY;
            }

            Position = PlayerPosition + new Vector3(0f, EyeHeight, 0f);
            Turn = MathHelper.WrapAngle(Turn - StickX * LookSpeed);
            Tilt = MathHelper.Clamp(Tilt + TiltStick * LookSpeed, MinimumTilt, MaximumTilt);
            if (Step == Steps.Aim)
            {
                Zoom = MathHelper.Clamp(Zoom + ZoomStick * ZoomSpeed, -MaximumZoom, MaximumZoom);
                ShownPhotoTicksLeft = Math.Max(0, ShownPhotoTicksLeft - 1);
            }
            else if (Step == Steps.AfterShot)
            {
                --AfterShotTicksLeft;
                if (AfterShotTicksLeft < 0)
                {
                    Step = Steps.Aim;
                }
            }

            TitleTicksLeft = Math.Max(0, TitleTicksLeft - 1);
            LevelTicksLeft = Math.Max(0, LevelTicksLeft - 1);
        }

        /// <summary>
        /// The button: the next frame is the picture, when there is room for one more.
        /// </summary>
        public void Shoot(PhotoRecord Record)
        {
            if (Step == Steps.Aim && PhotoRecord.GetFreeSlot(Record.ArrayPhoto) != PhotoRecord.NoSlot)
            {
                Step = Steps.Shutter;
            }
        }

        /// <summary>
        /// The picture is taken: the shutter closes and opens again, and the photo shows for a while.
        /// </summary>
        public void ShowShot(Photo NewPhoto, string PhotoTitle, bool IsLevelUp)
        {
            Step = Steps.AfterShot;
            AfterShotTicksLeft = AfterShotTicks;
            ShownPhoto = NewPhoto;
            ShownPhotoTicksLeft = ShownPhotoTicks;
            if (PhotoTitle == string.Empty)
            {
                return;
            }

            Title = PhotoTitle;
            TitleTicksLeft = TitleTicks;
            if (IsLevelUp)
            {
                LevelTicksLeft = LevelTicks;
            }
        }

        /// <summary>
        /// DrawTakePhoto and DrawTakePhotoSystem.
        /// </summary>
        public void Draw(CustomSpriteBatch g, PhotoRecord Record)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawMarks(g);
            g.End();
            ListTriangle.Clear();
            ListLine.Clear();
            if (Step == Steps.AfterShot)
            {
                AddShutter();
            }

            AddCorners();
            DrawShapes();
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, FrameWidth, BrightSky2Interface.MenuHeight, Color.Black);
            Interface.FillBox(g, BrightSky2Interface.ScreenWidth - FrameWidth, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, FrameWidth, Color.Black);
            Interface.FillBox(g, 0, BrightSky2Interface.MenuHeight - FrameWidth, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
            if (Step != Steps.AfterShot && ShownPhoto != null && ShownPhotoTicksLeft > 0)
            {
                DrawPreview(g);
            }

            DrawTexts(g, Record);
            g.End();
        }

        private void DrawMarks(CustomSpriteBatch g)
        {
            Rectangle CrossSource = new Rectangle(MarkSize, 1, MarkSize, MarkSize - 1);
            Rectangle CornerSource = new Rectangle(0, 0, MarkSize, MarkSize);
            DrawMark(g, CenterX - MarkSize, CenterY - MarkSize, CrossSource, SpriteEffects.None);
            DrawMark(g, CenterX - MarkSize, CenterY, CrossSource, SpriteEffects.FlipVertically);
            DrawMark(g, CenterX, CenterY - MarkSize, CrossSource, SpriteEffects.FlipHorizontally);
            DrawMark(g, CenterX, CenterY, CrossSource, SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically);
            DrawMark(g, CenterX - CornerX, CenterY - CornerY, CornerSource, SpriteEffects.None);
            DrawMark(g, CenterX - CornerX, CenterY + CornerY - MarkSize, CornerSource, SpriteEffects.FlipVertically);
            DrawMark(g, CenterX + CornerX - MarkSize, CenterY - CornerY, CornerSource, SpriteEffects.FlipHorizontally);
            DrawMark(g, CenterX + CornerX - MarkSize, CenterY + CornerY - MarkSize, CornerSource, SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically);
        }

        private void DrawMark(CustomSpriteBatch g, int X, int Y, Rectangle Source, SpriteEffects Flip)
        {
            g.Draw(MarkPicture, new Rectangle(X, Y, MarkSize, MarkSize), Source, Color.White, 0f, Vector2.Zero, Flip, 0f);
        }

        /// <summary>
        /// The twelve blades of the shutter, closing in over the picture then out of it again.
        /// </summary>
        private void AddShutter()
        {
            Vector3 Center = new Vector3(CenterX, CenterY, 0f);
            float Radius = Center.Length();
            float BladeAngle = MathHelper.PiOver2 * (AfterShotTicks - AfterShotTicksLeft - 1) / BladeSteps;
            if (BladeAngle > MathHelper.PiOver2)
            {
                BladeAngle = MathHelper.Pi - BladeAngle;
            }

            for (int B = 0; B < BladeCount; ++B)
            {
                Matrix SpokeTurn = Matrix.CreateRotationZ(MathHelper.Pi + B * MathHelper.TwoPi / BladeCount);
                Vector3 Foot = Center + Vector3.Transform(new Vector3(0f, -Radius, 0f), SpokeTurn);
                Vector3 Edge = Vector3.Transform(new Vector3(BladeLength * Radius, 0f, 0f), SpokeTurn);
                Vector3 TurnedEdge = Vector3.Transform(Edge, Matrix.CreateRotationZ(BladeAngle));
                ListTriangle.Add(new VertexPositionColor(Foot, Color.Black));
                ListTriangle.Add(new VertexPositionColor(Foot + Edge, Color.Black));
                ListTriangle.Add(new VertexPositionColor(Foot + TurnedEdge, Color.Black));
                ListLine.Add(new VertexPositionColor(Foot, BladeEdgeColor));
                ListLine.Add(new VertexPositionColor(Foot + TurnedEdge, BladeEdgeColor));
            }
        }

        /// <summary>
        /// The round corners of the black frame.
        /// </summary>
        private void AddCorners()
        {
            for (int C = 0; C < 4; ++C)
            {
                bool IsRight = C % 2 != 0;
                bool IsBottom = C >= 2;
                Vector3 Corner = Vector3.Zero;
                Vector3 Center = new Vector3(CornerReach, CornerReach, 0f);
                Vector3 Side = new Vector3(-CornerRadius, -CornerRadius, 0f);
                if (IsRight)
                {
                    Corner.X = BrightSky2Interface.ScreenWidth;
                    Center.X = BrightSky2Interface.ScreenWidth - CornerReach;
                    Side.X = CornerRadius;
                }

                if (IsBottom)
                {
                    Corner.Y = BrightSky2Interface.MenuHeight;
                    Center.Y = BrightSky2Interface.MenuHeight - CornerReach;
                    Side.Y = CornerRadius;
                }

                for (int S = 0; S < CornerSteps; ++S)
                {
                    float Angle = S * MathHelper.PiOver2 / CornerSteps;
                    float NextAngle = (S + 1) * MathHelper.PiOver2 / CornerSteps;
                    ListTriangle.Add(new VertexPositionColor(Corner, Color.Black));
                    ListTriangle.Add(new VertexPositionColor(Center + new Vector3(Side.X * (float)Math.Cos(Angle), Side.Y * (float)Math.Sin(Angle), 0f), Color.Black));
                    ListTriangle.Add(new VertexPositionColor(Center + new Vector3(Side.X * (float)Math.Cos(NextAngle), Side.Y * (float)Math.Sin(NextAngle), 0f),
                        Color.Black));
                }

                AddCornerSide(Corner, new Vector3(Center.X + Side.X, Center.Y, 0f), new Vector3(Corner.X, Center.Y, 0f));
                AddCornerSide(Corner, new Vector3(Center.X, Center.Y + Side.Y, 0f), new Vector3(Center.X, Corner.Y, 0f));
            }
        }

        private void AddCornerSide(Vector3 Corner, Vector3 ArcEnd, Vector3 ScreenEnd)
        {
            ListTriangle.Add(new VertexPositionColor(Corner, Color.Black));
            ListTriangle.Add(new VertexPositionColor(ArcEnd, Color.Black));
            ListTriangle.Add(new VertexPositionColor(ScreenEnd, Color.Black));
        }

        private void DrawShapes()
        {
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (EffectPass ActivePass in ShapeEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ListTriangle.ToArray(), 0, ListTriangle.Count / 3);
                if (ListLine.Count > 0)
                {
                    Device.DrawUserPrimitives(PrimitiveType.LineList, ListLine.ToArray(), 0, ListLine.Count / 2);
                }
            }
        }

        /// <summary>
        /// The photo just taken, in its white border, fading out at the end.
        /// </summary>
        private void DrawPreview(CustomSpriteBatch g)
        {
            int Alpha = FullAlpha;
            if (ShownPhotoTicksLeft < ShownPhotoFadeTicks)
            {
                Alpha = Math.Max(0, FullAlpha - (ShownPhotoFadeTicks - ShownPhotoTicksLeft) * ShownPhotoFadeRate);
            }

            float Opacity = Alpha / (float)FullAlpha;
            int Left = PreviewPlace.X;
            int Top = PreviewPlace.Y;
            Interface.FillBox(g, Left - 2, Top - 2, Left + 104, Top + 84, new Color(32, 32, 32) * (Opacity * 2f / 3f));
            Interface.FillBox(g, Left - 6, Top - 6, Left + 102, Top + 82, Color.Black * Opacity);
            Interface.FillBox(g, Left - 5, Top - 5, Left + 101, Top + 81, Color.White * Opacity);
            g.Draw(ShownPhoto.GetPicture(Device), PreviewPlace, Color.White * Opacity);
        }

        private void DrawTexts(CustomSpriteBatch g, PhotoRecord Record)
        {
            int Bottom = BrightSky2Interface.MenuHeight;
            if (TitleTicksLeft > 0)
            {
                DrawText(g, Title, 0x14, Bottom - 0x24);
            }
            else
            {
                DrawText(g, "W: Confirm Picture", 0x28, Bottom - 0x29);
                DrawText(g, "Q/E: Zoom  F: Back", 0xF0, Bottom - 0x29);
                DrawText(g, "D: Take Picture", 0x28, Bottom - 0x15);
            }

            if (LevelTicksLeft > 0)
            {
                string LevelText = "Max's photography level increased!";
                DrawText(g, LevelText, 0xF6 - Interface.Font.GetTextWidth(LevelText) / 2, 0x140);
            }

            int PhotoCount = PhotoRecord.CountPhotos(Record.ArrayPhoto);
            string CountText = PhotoCount + "/" + PhotoRecord.CarriedCount;
            if (PhotoCount >= PhotoRecord.CarriedCount)
            {
                Interface.Font.DrawText(g, CountText, 0x1B8, Bottom - 0x2E, 0xFF, 0x20, 0x10, FullAlpha);
            }
            else
            {
                DrawText(g, CountText, 0x1B8, Bottom - 0x2E);
            }
        }

        private void DrawText(CustomSpriteBatch g, string Text, int X, int Y)
        {
            Interface.Font.DrawText(g, Text, X, Y, byte.MaxValue, byte.MaxValue, byte.MaxValue, FullAlpha);
        }

        public void Dispose()
        {
            ShapeEffect.Dispose();
        }
    }
}
