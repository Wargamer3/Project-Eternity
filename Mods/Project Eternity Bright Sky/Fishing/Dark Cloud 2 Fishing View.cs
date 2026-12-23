using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What Dark Cloud 2's fishing draws in the world (sgDrawFishing): the bent rod, its line, the float with its hook and bait or the lure, the
    /// mark where the hook would go, and the fish in Max's hand; then on the screen (sgSystemDrawFishing) the line's strain and how far the
    /// fish still is.
    /// </summary>
    public class DarkCloud2FishingView
    {
        private const int CursorAllowed = 0;
        private const int CursorRefused = 1;
        private const int FishCaughtMotion = 2;
        private static readonly Vector3 BaitOffset = new Vector3(0f, -3.5f, 1f);

        /// <summary>
        /// The line's grey, an eighth opaque on the game's 448 lines.
        /// </summary>
        private const int LineGrey = 0xDC;
        private const float LineOpacity = 0.125f;
        private const float GameHeight = 448f;

        /// <summary>
        /// The pictures of the screen: the strain gauge upright on the right, the line's length under it.
        /// </summary>
        private const int GaugeWidth = 0xA8;
        private const int GaugeHeight = 0x34;
        private const int StrainTop = BrightSky2Interface.MenuHeight - 0xD7;
        private const int StrainLeft = 0x1D5;
        private const int StrainRight = 0x1E1;
        private const int StrainStart = StrainTop + 0x14;
        private const int StrainEnd = StrainTop + 0x96;
        private const int StrainPictureLeft = 0x1C3;
        private const int StrainPictureWidth = 0x33;
        private const int StrainPictureHeight = 0xA7;
        private const int ReachTop = BrightSky2Interface.MenuHeight - 0x47;
        private const int ReachLeft = 0x156;
        private const int ReachRight = 0x1C4;
        private const int ReachBarTop = ReachTop + 0x25;
        private const int ReachBarBottom = ReachTop + 0x2A;
        private const int ReachPictureLeft = 0x146;
        private const int ReachPictureHeight = 0x36;
        private const int DigitTop = BrightSky2Interface.MenuHeight - 0x36;
        private const int DigitV = 0x72;
        private const int DigitWidth = 12;
        private const int DigitHeight = 14;
        private static readonly int[] ArrayDigitLeft = { 0x18B, 0x194, 0x1A3 };

        private const int BannerLeft = 0x80;
        private const int BannerWidth = 0x100;
        private const int CaughtTop = 0xBD;
        private const int CaughtHeight = 0x26;
        private const int HitTop = 0xB8;
        private const int HitHeight = 0x30;
        private const int HitV = 0x50;
        private const int ArrowWidth = 0x1A;
        private const int ArrowHeight = 0x16;
        private const int ArrowDistance = 24;
        private const int ArrowReach = 16;
        private const int ArrowRise = 14;

        private readonly GraphicsDevice Device;
        private readonly BrightSky2Interface Interface;
        private readonly BasicEffect LineEffect;
        private readonly VertexPositionColor[] ArrayLineVertex;
        private readonly Texture2D GaugeSheet;
        private readonly Texture2D BannerSheet;
        private readonly Texture2D ActionSheet;
        private readonly DarkCloud2RodModel BaitRod;
        private readonly DarkCloud2RodModel LureRod;
        private readonly CharacterModel CursorModel;
        private readonly CharacterModel FloatModel;
        private readonly CharacterModel HookModel;

        /// <summary>
        /// The bait or the lure on the rod and the caught fish, or null.
        /// </summary>
        public CharacterModel BaitModel;
        public CharacterModel FishModel;
        private float AnimationSeconds;

        public DarkCloud2FishingView(GraphicsDevice Device, BrightSky2Interface Interface, CharacterModel BaitRodModel, CharacterModel LureRodModel,
            CharacterModel CursorModel, CharacterModel FloatModel, CharacterModel HookModel, List<string> ListLoadError)
        {
            this.Device = Device;
            this.Interface = Interface;
            this.CursorModel = CursorModel;
            this.FloatModel = FloatModel;
            this.HookModel = HookModel;
            BaitRod = new DarkCloud2RodModel(BaitRodModel);
            LureRod = new DarkCloud2RodModel(LureRodModel);
            GaugeSheet = LoadPicture(DarkCloud2FishingContent.GaugePicture, ListLoadError);
            BannerSheet = LoadPicture(DarkCloud2FishingContent.BannerPicture, ListLoadError);
            ActionSheet = LoadPicture(DarkCloud2FishingContent.ActionPicture, ListLoadError);
            LineEffect = new BasicEffect(Device);
            LineEffect.VertexColorEnabled = true;
            ArrayLineVertex = new VertexPositionColor[(DarkCloud2FishingLine.PointCount + 1) * 2];
            BaitModel = null;
            FishModel = null;
            AnimationSeconds = 0f;
        }

        private Texture2D LoadPicture(string PictureName, List<string> ListLoadError)
        {
            return BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, PictureName),
                ListLoadError);
        }

        public DarkCloud2RodModel GetRod(bool IsLureRod)
        {
            if (IsLureRod)
            {
                return LureRod;
            }

            return BaitRod;
        }

        private static Matrix GetHandWorld(ActionCharacter Player)
        {
            Matrix HandWorld;
            Player.GetObjectWorld(DarkCloud2FishingGame.RodFrame, out HandWorld);
            return HandWorld;
        }

        private static Matrix CreatePose(Vector3 Right, Vector3 Up, Vector3 Backward, Vector3 Position)
        {
            Matrix Pose = Matrix.Identity;
            Pose.Right = Vector3.Normalize(Right);
            Pose.Up = Vector3.Normalize(Up);
            Pose.Backward = Vector3.Normalize(Backward);
            Pose.Translation = Position;
            return Pose;
        }

        /// <summary>
        /// SetUkiPose for the float: it stands up along its weights.
        /// </summary>
        private static Matrix GetFloatPose(DarkCloud2FishingLine Line)
        {
            DarkCloud2LinePoint[] ArrayPoint = Line.Float.ArrayPoint;
            Vector3 Top = ArrayPoint[0].Position;
            Vector3 Base = (ArrayPoint[1].Position + ArrayPoint[2].Position + ArrayPoint[3].Position) / 3f;
            Vector3 Up = Top - Base;
            Vector3 Right = Vector3.Cross(Base - Top, ArrayPoint[1].Position - Top);
            return CreatePose(Right, Up, Vector3.Cross(Vector3.Normalize(Right), Vector3.Normalize(Up)), Line.FloatPosition);
        }

        /// <summary>
        /// SetUkiPose for the hook.
        /// </summary>
        private static Matrix GetHookPose(DarkCloud2FishingLine Line)
        {
            DarkCloud2LinePoint[] ArrayPoint = Line.Hook.ArrayPoint;
            Vector3 Top = ArrayPoint[0].Position;
            Vector3 Down = Vector3.Normalize((ArrayPoint[1].Position + ArrayPoint[2].Position) * 0.5f - Top);
            Vector3 Normal = Vector3.Normalize(Vector3.Cross(Down, ArrayPoint[2].Position - Top));
            return CreatePose(Vector3.Cross(Normal, Down), -Down, Normal, Line.HookPosition);
        }

        /// <summary>
        /// SetLurePose. A rod without a lure has a single weight there: it hangs straight.
        /// </summary>
        private static Matrix GetLurePose(DarkCloud2FishingLine Line)
        {
            DarkCloud2LinePoint[] ArrayPoint = Line.Hook.ArrayPoint;
            if (ArrayPoint.Length < 3)
            {
                return Matrix.CreateRotationZ(-MathHelper.PiOver2) * Matrix.CreateTranslation(Line.HookPosition);
            }

            Vector3 Length = Vector3.Normalize(ArrayPoint[1].Position - ArrayPoint[0].Position);
            Vector3 Normal = Vector3.Normalize(Vector3.Cross(Length, ArrayPoint[2].Position - ArrayPoint[0].Position));
            return CreatePose(Length, Vector3.Cross(Normal, Length), Normal, Line.HookPosition);
        }

        private void DrawModel(CharacterModel DrawnModel, Matrix World, GameTime gameTime, AlphaTestEffect ModelEffect, GridFloorCamera Camera,
            DungeonLighting Lighting, Vector3 Ambient)
        {
            if (DrawnModel == null)
            {
                return;
            }

            DrawnModel.SetLighting(Lighting, Ambient, World);
            DrawnModel.Draw(Device, gameTime, ModelEffect, Camera.View, Camera.Projection, World, 1f);
        }

        public void Draw(GameTime gameTime, AlphaTestEffect ModelEffect, GridFloorCamera Camera, DungeonLighting Lighting, Vector3 Ambient,
            DarkCloud2FishingGame Game)
        {
            AnimationSeconds += (float)gameTime.ElapsedGameTime.TotalSeconds;
            DarkCloud2FishingLine Line = Game.Line;
            DarkCloud2RodModel Rod = GetRod(Game.IsLureRod);
            Matrix HandWorld = GetHandWorld(Game.Player);
            Rod.Bend(HandWorld, Line);
            DrawModel(Rod.Model, HandWorld, gameTime, ModelEffect, Camera, Lighting, Ambient);

            Matrix EndPose;
            Matrix FishPose;
            if (Game.IsLureRod)
            {
                EndPose = GetLurePose(Line);
                FishPose = CreatePose(EndPose.Backward, EndPose.Up, -EndPose.Right, EndPose.Translation);
                if (Line.IsHookVisible)
                {
                    DrawModel(BaitModel, EndPose, gameTime, ModelEffect, Camera, Lighting, Ambient);
                }
            }
            else
            {
                EndPose = GetHookPose(Line);
                FishPose = CreatePose(-EndPose.Right, EndPose.Backward, EndPose.Up, EndPose.Translation);
                DrawModel(FloatModel, GetFloatPose(Line), gameTime, ModelEffect, Camera, Lighting, Ambient);
                if (Line.IsHookVisible)
                {
                    DrawModel(HookModel, EndPose, gameTime, ModelEffect, Camera, Lighting, Ambient);
                    Matrix BaitPose = FishPose;
                    BaitPose.Translation = Vector3.Transform(BaitOffset, EndPose);
                    DrawModel(BaitModel, BaitPose, gameTime, ModelEffect, Camera, Lighting, Ambient);
                }
            }

            if (Game.CaughtKind != null && FishModel != null)
            {
                FishModel.Pose(FishCaughtMotion, AnimationSeconds, true);
                DrawModel(FishModel, Matrix.CreateScale(Game.Fish.WidthScale, Game.Fish.WidthScale, Game.Fish.LengthScale) * FishPose, gameTime, ModelEffect,
                    Camera, Lighting, Ambient);
            }

            if (Game.Mode == DarkCloud2FishingGame.Modes.Aim)
            {
                int CursorMotion = CursorRefused;
                if (Game.IsCastAllowed)
                {
                    CursorMotion = CursorAllowed;
                }

                CursorModel.Pose(CursorMotion, AnimationSeconds, true);
                DrawModel(CursorModel, Matrix.CreateTranslation(Game.CastPoint), gameTime, ModelEffect, Camera, Lighting, Ambient);
            }

            DrawLine(Camera, Line);
        }

        /// <summary>
        /// DrawFishingLine: from the tip to the hook, unseen under the water, or straight to the fish.
        /// </summary>
        private void DrawLine(GridFloorCamera Camera, DarkCloud2FishingLine Line)
        {
            float Opacity = Math.Min(1f, LineOpacity * Device.Viewport.Height / GameHeight);
            Color SeenColor = Color.FromNonPremultiplied(LineGrey, LineGrey, LineGrey, (int)(255f * Opacity));
            int VertexCount = 0;
            Vector3 Start = Line.RodTipPosition;
            if (Line.IsInBattle)
            {
                VertexCount = AddSegment(VertexCount, Start, Line.FishPosition, SeenColor, SeenColor);
            }
            else
            {
                Color StartColor = SeenColor;
                for (int P = Line.Top + 1; P < DarkCloud2FishingLine.PointCount; ++P)
                {
                    Vector3 End = Line.ArrayPoint[P].Position;
                    Color EndColor = SeenColor;
                    if (End.Y < Line.WaterLevel)
                    {
                        EndColor = Color.Transparent;
                    }

                    VertexCount = AddSegment(VertexCount, Start, End, StartColor, EndColor);
                    Start = End;
                    StartColor = EndColor;
                }
            }

            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            LineEffect.View = Camera.View;
            LineEffect.Projection = Camera.Projection;
            foreach (EffectPass ActivePass in LineEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.LineList, ArrayLineVertex, 0, VertexCount / 2);
            }

            Device.DepthStencilState = DepthStencilState.Default;
        }

        private int AddSegment(int VertexCount, Vector3 Start, Vector3 End, Color StartColor, Color EndColor)
        {
            ArrayLineVertex[VertexCount] = new VertexPositionColor(Start, StartColor);
            ArrayLineVertex[VertexCount + 1] = new VertexPositionColor(End, EndColor);
            return VertexCount + 2;
        }

        public void DrawInterface(CustomSpriteBatch g, GridFloorCamera Camera, DarkCloud2FishingGame Game)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (Game.Mode == DarkCloud2FishingGame.Modes.Battle)
            {
                DrawPullArrow(g, Camera, Game.Line);
                DrawReach(g, Game);
                DrawStrain(g, Game.Tension);
            }

            if (Game.CaughtShown > 0)
            {
                Interface.DrawRect(g, BannerSheet, BannerLeft, CaughtTop, BannerWidth, CaughtHeight, 0, 0, Color.White);
            }

            if (Game.HitShown > 0)
            {
                Interface.DrawRect(g, BannerSheet, BannerLeft, HitTop, BannerWidth, HitHeight, 0, HitV, Color.White);
            }

            if (Game.EventShade > 0f)
            {
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * Game.EventShade);
            }

            g.End();
            Game.Notice.Draw(g);
        }

        /// <summary>
        /// DrawFishingActionChance: the side the fish pulls to, where the line meets the water.
        /// </summary>
        private void DrawPullArrow(CustomSpriteBatch g, GridFloorCamera Camera, DarkCloud2FishingLine Line)
        {
            if (Line.ChanceTime <= 0)
            {
                return;
            }

            Vector3 Fish = Line.FishPosition;
            Vector3 ToRod = Line.RodTipPosition - Fish;
            Vector3 WaterPoint = Fish + ToRod * ((Line.WaterLevel - Fish.Y) / ToRod.Y);
            Vector3 Screen = BrightSky2Interface.ProjectToScreen(WaterPoint, Camera.View, Camera.Projection);
            if (Screen.Z >= 1f)
            {
                return;
            }

            int CenterX = (int)Screen.X + Line.ChanceSide * ArrowDistance;
            int CenterY = (int)(Screen.Y * BrightSky2Interface.MenuHeight / BrightSky2Interface.ScreenHeight);
            int SourceX = 0;
            if (Line.ChanceSide > 0)
            {
                SourceX = ArrowWidth;
            }

            Interface.DrawStretch(g, ActionSheet, CenterX - ArrowReach, CenterY - ArrowRise, 2 * ArrowReach, 2 * ArrowRise, SourceX, ArrowHeight, ArrowWidth,
                ArrowHeight, Color.White);
        }

        private void DrawReach(CustomSpriteBatch g, DarkCloud2FishingGame Game)
        {
            Interface.FillBox(g, ReachLeft, ReachBarTop, ReachRight, ReachBarBottom, new Color(0x15, 0x29, 0x47) * 0.75f);
            int FishLeft = ReachLeft + (int)((ReachRight - ReachLeft) * Game.LandRate);
            Interface.FillBox(g, FishLeft, ReachBarTop, ReachRight, ReachBarBottom, new Color(0x15, 0x29, 0xFF));
            Interface.DrawRect(g, GaugeSheet, ReachPictureLeft, ReachTop, GaugeWidth, ReachPictureHeight, 0, GaugeHeight, Color.White);
            int Length = (int)(Game.Line.Length / 2f);
            int[] ArrayDigit = { Length / 100, Length % 100 / 10, Length % 10 };
            for (int D = 0; D < ArrayDigit.Length; ++D)
            {
                Interface.DrawRect(g, GaugeSheet, ArrayDigitLeft[D], DigitTop, DigitWidth, DigitHeight, ArrayDigit[D] * DigitWidth, DigitV, Color.White);
            }
        }

        private void DrawStrain(CustomSpriteBatch g, float Tension)
        {
            Interface.FillBox(g, StrainLeft, StrainStart, StrainRight, StrainEnd, new Color(0x15, 0x29, 0x47) * 0.75f);
            Color LowColor = new Color(21, 41, 255);
            Color HighColor = Color.Lerp(LowColor, new Color(255, 20, 10), Tension);
            int FillTop = StrainStart + (int)((StrainEnd - StrainStart) * (1f - Tension));
            for (int Y = FillTop; Y < StrainEnd; ++Y)
            {
                Interface.FillBox(g, StrainLeft, Y, StrainRight, Y + 1, Color.Lerp(HighColor, LowColor, (Y - FillTop) / (float)(StrainEnd - FillTop)));
            }

            Interface.DrawGradient(g, StrainLeft, StrainStart, StrainRight, StrainEnd, Color.White * 0.25f, Color.Transparent);
            if (GaugeSheet != null)
            {
                Rectangle Source = new Rectangle(0, 0, GaugeWidth, GaugeHeight);
                Vector2 Center = new Vector2(StrainPictureLeft + StrainPictureWidth / 2f, StrainTop + StrainPictureHeight / 2f);
                Vector2 Scale = new Vector2(StrainPictureHeight / (float)GaugeWidth, StrainPictureWidth / (float)GaugeHeight);
                g.Draw(GaugeSheet, Center, Source, Color.White, MathHelper.PiOver2, new Vector2(GaugeWidth / 2f, GaugeHeight / 2f), Scale,
                    SpriteEffects.None, 0f);
            }
        }

        public void Dispose()
        {
            LineEffect.Dispose();
            foreach (Texture2D ActiveSheet in new Texture2D[] { GaugeSheet, BannerSheet, ActionSheet })
            {
                if (ActiveSheet != null)
                {
                    ActiveSheet.Dispose();
                }
            }
        }
    }
}
