using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The aquarium's picture (CAquarium::Draw in menu/menuaqua.cpp): the fish, the tank, the bubbles, the rippling surface and the glass that bends what
    /// is behind it, seen by a camera that turns around it (mgCCameraFollow).
    /// </summary>
    public class DarkCloud2AquariumView
    {
        private const float HalfFrameHeight = BrightSky2Interface.ModelFrameHeight / 2f;

        /// <summary>
        /// The menus' own projection (MenuDrawEnv), nearer than the floors'.
        /// </summary>
        private const float MenuProjection = 800f;
        private const float AspectRatio = BrightSky2Interface.ModelFrameWidth / BrightSky2Interface.ModelFrameHeight;
        private const float NearPlane = 1f;
        private const float FarPlane = 1000f;

        private const float StartDistance = 140f;
        private const float FoodDistance = 150f;
        private const float NearestDistance = 130f;
        private const float FarthestDistance = 262f;
        private const float LowestHeight = -20f;
        private const float HighestHeight = 90f;
        private const float TurnRate = 0.04f;
        private const float MoveRate = 2f;
        private static readonly Vector3 LookPoint = new Vector3(0f, 35f, 0f);

        private const int WaterRows = 24;
        private const int WaterColumns = 16;
        private const float WaveSpeed = 0.15f;
        private const float WaveDamping = 0.0045f;
        private const float WaterDistortion = 10f;

        /// <summary>
        /// The reflection laid over the surface moves ten times more than what shows through it, at 0x30 of 128.
        /// </summary>
        private const float ReflectionRate = 10f;
        private const float ReflectionOpacity = 48f / 128f;
        private const float SurfaceOpacity = 8f / 128f;
        private static readonly Vector3 WaterSize = new Vector3(68f, 0f, 43f);
        private static readonly Vector3 WaterPlace = new Vector3(-34f, 47f, -21.5f);
        private const float WaterSeenFromBelow = 46.8f;

        private static readonly Vector3 GroundAmbient = new Vector3(64f, 64f, 64f);
        private static readonly Vector3 FishAmbient = new Vector3(64f, 92f, 128f);
        private static readonly Vector3 WeakAmbient = new Vector3(172f, 64f, 64f);
        private static readonly Vector3 SurfaceAmbient = new Vector3(128f, 128f, 128f);
        private static readonly Vector3[] ArrayLightColor = { new Vector3(128f, 128f, 128f), new Vector3(146f, 100f, 100f), new Vector3(146f, 66f, 144f) };

        private const float BubbleSize = 0.4f;
        private static readonly Rectangle BubbleCell = new Rectangle(248, 100, 8, 8);
        private const float MarkSize = 3f;
        private const float MarkRise = 5.3f;
        private const float MarkHop = 0.8f;
        private const int MarkSheetLeft = 106;
        private const int MarkCellSize = 22;
        private const float DropBoxWidth = 0.3f;
        private const float DropBoxHeight = 1f;
        private const float DropBoxStep = 2.4f;
        private static readonly Color DropBoxColor = Color.FromNonPremultiplied(0x80, 0x80, 0xC8, 0xBF);
        private const float LoveScale = 1.5f;

        /// <summary>
        /// How far the picture behind each glass wall is drawn in, in pixels of the game's screen, and moved away from the camera.
        /// </summary>
        private const float GlassInsetX = 12f / 512f;
        private const float GlassInsetY = 6f / 416f;
        private const float GlassShift = 1.5f;
        private const float GlassTop = 47f;
        private const float GlassBottom = 15f;
        private const float GlassMiddle = 16.5f;

        private readonly GraphicsDevice Device;
        private readonly DarkCloud2FishModels Models;
        private readonly DungeonWaterSurface Water;
        private readonly DungeonLighting Lighting;
        private readonly OpeningFrame Frame;
        private readonly BasicEffect SpriteEffect;
        private readonly VertexPositionColorTexture[] ArraySpriteVertex;
        private readonly VertexPositionColorTexture[] ArrayWaterVertex;
        private readonly short[] ArrayWaterIndex;
        private readonly VertexPositionTexture[] ArrayGlassVertex;
        private readonly BlendState BubbleBlend;
        public readonly Texture2D Sheet;
        private readonly Texture2D EffectSheet;
        private readonly Texture2D ReflectionPicture;
        private int SpriteCount;

        private readonly ActionMotion LoveMotion;

        /// <summary>
        /// The bait in the water, or null.
        /// </summary>
        public CharacterModel FoodModel;
        public bool IsDropLineShown;
        public bool IsLoveShown;

        private float Angle;
        private float Height;
        private float Distance;
        private Vector3 CameraPosition;
        public Matrix View;
        public readonly Matrix Projection;

        public DarkCloud2AquariumView(GraphicsDevice Device, DarkCloud2FishModels Models, List<string> ListLoadError)
        {
            this.Device = Device;
            this.Models = Models;
            Vector4 RippleParameters = new Vector4(WaveSpeed, WaveDamping, 0f, WaterDistortion);
            Water = new DungeonWaterSurface(Device, new DungeonWaterSurfaceInfo(DarkCloud2AquariumContent.PieceSurface, WaterRows, WaterColumns, Vector3.Zero, WaterSize,
                Vector3.Zero, RippleParameters, new Vector3(CharacterModel.FullIntensity), new bool[3], DungeonWaterSurfaceInfo.NoPart));
            Water.HasOwner = true;
            Water.IsOwnerShown = true;
            Lighting = new DungeonLighting();
            Frame = new OpeningFrame(Device);
            SpriteEffect = new BasicEffect(Device);
            SpriteEffect.VertexColorEnabled = true;
            ArraySpriteVertex = new VertexPositionColorTexture[6 * 1024];
            ArrayWaterVertex = new VertexPositionColorTexture[WaterRows * WaterColumns];
            ArrayWaterIndex = CreateWaterIndices();
            ArrayGlassVertex = new VertexPositionTexture[4];
            BubbleBlend = new BlendState();
            BubbleBlend.ColorSourceBlend = Blend.SourceAlpha;
            BubbleBlend.ColorDestinationBlend = Blend.One;
            BubbleBlend.AlphaSourceBlend = Blend.Zero;
            BubbleBlend.AlphaDestinationBlend = Blend.One;
            Sheet = Models.LoadPicture(BrightSky2Content.InterfaceTextureFolder, DarkCloud2AquariumContent.SheetPicture);
            EffectSheet = Models.LoadPicture(BrightSky2Content.InterfaceTextureFolder, DarkCloud2AquariumContent.EffectPicture);
            ReflectionPicture = Models.LoadPicture(BrightSky2Content.InterfaceTextureFolder, DarkCloud2AquariumContent.ReflectionPicture);
            SpriteCount = 0;
            StoryEventPack LovePack = new StoryEventPack();
            LovePack.Read(DarkCloud2AquariumContent.LoveScriptPath, ListLoadError);
            LoveMotion = new ActionMotion(LovePack.ListMotion, LovePack.ListMotionName);
            FoodModel = null;
            IsDropLineShown = false;
            IsLoveShown = false;
            float FieldOfView = 2f * (float)Math.Atan(HalfFrameHeight / MenuProjection);
            Projection = Matrix.CreatePerspectiveFieldOfView(FieldOfView, AspectRatio, NearPlane, FarPlane);
            ResetCamera();
        }

        private static short[] CreateWaterIndices()
        {
            short[] ArrayIndex = new short[(WaterRows - 1) * (WaterColumns - 1) * 6];
            int I = 0;
            for (int R = 0; R < WaterRows - 1; ++R)
            {
                for (int C = 0; C < WaterColumns - 1; ++C)
                {
                    int Here = R * WaterColumns + C;
                    foreach (int Corner in new int[] { Here, Here + WaterColumns, Here + 1, Here + 1, Here + WaterColumns, Here + WaterColumns + 1 })
                    {
                        ArrayIndex[I] = (short)Corner;
                        ++I;
                    }
                }
            }

            return ArrayIndex;
        }

        public void ResetCamera()
        {
            Angle = 0f;
            Height = 0f;
            Distance = StartDistance;
            CameraPosition = GetCameraGoal();
            SetView();
        }

        private Vector3 GetCameraGoal()
        {
            return LookPoint + new Vector3(Distance * (float)Math.Sin(Angle), Height, Distance * (float)Math.Cos(Angle));
        }

        private void SetView()
        {
            View = Matrix.CreateLookAt(CameraPosition, LookPoint, Vector3.Up);
        }

        /// <summary>
        /// The sticks turn, raise and move the camera; with a bait in hand the left one is the bait's.
        /// </summary>
        public void MoveCamera(DarkCloud2AquariumPad Pad, bool IsFoodHeld)
        {
            float Turn = Pad.LookX;
            if (IsFoodHeld)
            {
                Distance = FoodDistance;
            }
            else
            {
                Turn += Pad.StickX;
                Distance = MathHelper.Clamp(Distance + MoveRate * Pad.StickY, NearestDistance, FarthestDistance);
            }

            Angle = MathHelper.WrapAngle(Angle - TurnRate * Turn);
            Height = MathHelper.Clamp(Height - MoveRate * Pad.LookY, LowestHeight, HighestHeight);
            CameraPosition += (GetCameraGoal() - CameraPosition) * 0.5f;
            SetView();
        }

        /// <summary>
        /// A stick's way along the ground, as the camera sees it.
        /// </summary>
        public Vector2 GetGroundMove(float StickX, float StickY)
        {
            float Cosine = (float)Math.Cos(Angle);
            float Sine = (float)Math.Sin(Angle);
            return new Vector2(StickX * Cosine + StickY * Sine, -StickX * Sine + StickY * Cosine);
        }

        public void StartLove()
        {
            IsLoveShown = true;
            LoveMotion.ResetMotion();
            LoveMotion.SetMotion(DarkCloud2AquariumContent.LoveMotion, ActionMotion.Hold | ActionMotion.Restart);
        }

        /// <summary>
        /// The surface's ripples, shaken somewhere each frame.
        /// </summary>
        public void Step(DarkCloud2Aquarium Aquarium)
        {
            Water.Shake(Aquarium.AquariumRandom.Next(WaterRows), Aquarium.AquariumRandom.Next(WaterColumns), Aquarium.Ripple);
            Water.Hamon();
            if (IsLoveShown)
            {
                LoveMotion.NormalDrive();
            }
        }

        private void DrawModel(CharacterModel DrawnModel, Matrix World, Vector3 Ambient, float Opacity, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            if (DrawnModel == null)
            {
                return;
            }

            DrawnModel.SetLighting(Lighting, Ambient, World);
            DrawnModel.Draw(Device, gameTime, ModelEffect, View, Projection, World, Opacity);
        }

        private void DrawPiece(DarkCloud2Aquarium Aquarium, string PieceName, Vector3 Ambient, float Opacity, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            DrawModel(Models.GetModel(DarkCloud2AquariumContent.GetTankModelPath(Aquarium.Tank, PieceName)), Matrix.Identity, Ambient, Opacity, gameTime, ModelEffect);
        }

        public void Draw(GameTime gameTime, AlphaTestEffect ModelEffect, DarkCloud2Aquarium Aquarium)
        {
            Lighting.SetLight(1, Vector3.Up, ArrayLightColor[Aquarium.Tank]);
            for (int L = 2; L <= DungeonLighting.LightCount; ++L)
            {
                Lighting.SetLight(L, Vector3.Zero, Vector3.Zero);
            }

            Frame.Begin(Device, Color.Black);
            foreach (DarkCloud2AquariumFish ActiveFish in Aquarium.ArrayFish)
            {
                if (ActiveFish != null)
                {
                    DrawFish(ActiveFish, gameTime, ModelEffect);
                }
            }

            DrawPiece(Aquarium, DarkCloud2AquariumContent.PieceGround, GroundAmbient, 1f, gameTime, ModelEffect);
            DrawPiece(Aquarium, DarkCloud2AquariumContent.PieceOrnament, GroundAmbient, 1f, gameTime, ModelEffect);
            if (Aquarium.Tank == DarkCloud2PartyFishing.TankFirst)
            {
                DrawModel(Models.GetModel(DarkCloud2AquariumContent.InnerPieceModelPath), Matrix.Identity, FishAmbient, 1f, gameTime, ModelEffect);
            }

            DrawPiece(Aquarium, DarkCloud2AquariumContent.PieceGlass, GroundAmbient, 1f, gameTime, ModelEffect);
            if (Aquarium.Food != null)
            {
                DrawModel(FoodModel, Aquarium.Food.GetWorld(), GroundAmbient, 1f, gameTime, ModelEffect);
            }

            DrawBubbles(Aquarium);
            DrawMarks(Aquarium);
            DrawPiece(Aquarium, DarkCloud2AquariumContent.PieceSurface, SurfaceAmbient, SurfaceOpacity, gameTime, ModelEffect);
            DrawPiece(Aquarium, DarkCloud2AquariumContent.PieceWater, SurfaceAmbient, SurfaceOpacity, gameTime, ModelEffect);
            if (Aquarium.Food != null && IsDropLineShown)
            {
                DrawDropLine(Aquarium.Food.Position);
            }

            DrawWater();
            DrawGlass();
            if (IsLoveShown)
            {
                CharacterModel LoveModel = Models.GetModel(DarkCloud2AquariumContent.LoveModelPath);
                LoveMotion.Pose(LoveModel);
                DrawModel(LoveModel, Matrix.CreateScale(LoveScale) * Matrix.CreateTranslation(Aquarium.LovePosition), GroundAmbient, 1f, gameTime, ModelEffect);
            }

            Frame.End(Device);
        }

        private void DrawFish(DarkCloud2AquariumFish DrawnFish, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            CharacterModel FishModel = Models.GetFishModel(DrawnFish.Slot);
            if (FishModel == null)
            {
                return;
            }

            Vector3 Ambient = FishAmbient;
            if (DrawnFish.IsFlashing)
            {
                Ambient = WeakAmbient;
            }

            DrawnFish.Motion.Pose(FishModel);
            DrawModel(FishModel, DrawnFish.GetWorld(), Ambient, 1f, gameTime, ModelEffect);
        }

        /// <summary>
        /// A picture that faces the screen, Width and Height of the world wide and high.
        /// </summary>
        private void AddSprite(Vector3 Center, float Width, float Height, Vector2 TopLeftSpot, Vector2 BottomRightSpot, Color SpriteColor)
        {
            Vector3 Right = new Vector3(View.M11, View.M21, View.M31) * (Width * 0.5f);
            Vector3 Up = new Vector3(View.M12, View.M22, View.M32) * (Height * 0.5f);
            VertexPositionColorTexture TopLeft = new VertexPositionColorTexture(Center - Right + Up, SpriteColor, TopLeftSpot);
            VertexPositionColorTexture TopRight = new VertexPositionColorTexture(Center + Right + Up, SpriteColor, new Vector2(BottomRightSpot.X, TopLeftSpot.Y));
            VertexPositionColorTexture BottomLeft = new VertexPositionColorTexture(Center - Right - Up, SpriteColor, new Vector2(TopLeftSpot.X, BottomRightSpot.Y));
            VertexPositionColorTexture BottomRight = new VertexPositionColorTexture(Center + Right - Up, SpriteColor, BottomRightSpot);
            foreach (VertexPositionColorTexture ActiveCorner in new VertexPositionColorTexture[] { TopLeft, TopRight, BottomLeft, BottomLeft, TopRight, BottomRight })
            {
                ArraySpriteVertex[SpriteCount] = ActiveCorner;
                ++SpriteCount;
            }

            if (SpriteCount == ArraySpriteVertex.Length)
            {
                FlushSprites();
            }
        }

        private void BeginSprites(Texture2D SpriteSheet, BlendState SpriteBlend, SamplerState SpriteSampler)
        {
            SpriteCount = 0;
            Device.BlendState = SpriteBlend;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SpriteSampler;
            SpriteEffect.World = Matrix.Identity;
            SpriteEffect.View = View;
            SpriteEffect.Projection = Projection;
            SpriteEffect.TextureEnabled = SpriteSheet != null;
            SpriteEffect.Texture = SpriteSheet;
        }

        private void FlushSprites()
        {
            if (SpriteCount == 0)
            {
                return;
            }

            foreach (EffectPass ActivePass in SpriteEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArraySpriteVertex, 0, SpriteCount / 3);
            }

            SpriteCount = 0;
        }

        private void DrawBubbles(DarkCloud2Aquarium Aquarium)
        {
            if (Sheet == null)
            {
                return;
            }

            BeginSprites(Sheet, BubbleBlend, SamplerState.LinearClamp);
            Vector2 SheetSize = new Vector2(Sheet.Width, Sheet.Height);
            Vector2 TopLeftSpot = new Vector2(BubbleCell.Left, BubbleCell.Top) / SheetSize;
            Vector2 BottomRightSpot = new Vector2(BubbleCell.Right, BubbleCell.Bottom) / SheetSize;
            foreach (DarkCloud2AquariumBubbles ActiveColumn in Aquarium.ListBubbles)
            {
                foreach (DarkCloud2AquariumBubbles.Bubble ActiveBubble in ActiveColumn.ArrayBubble)
                {
                    if (!ActiveBubble.IsGone)
                    {
                        AddSprite(ActiveBubble.Position, BubbleSize, BubbleSize, TopLeftSpot, BottomRightSpot,
                            Color.White * (ActiveBubble.Alpha / CharacterModel.FullIntensity));
                    }
                }
            }

            FlushSprites();
        }

        /// <summary>
        /// CAquaFishEff::Draw: what the fish feels, hopping over it.
        /// </summary>
        private void DrawMarks(DarkCloud2Aquarium Aquarium)
        {
            if (EffectSheet == null)
            {
                return;
            }

            BeginSprites(EffectSheet, BlendState.AlphaBlend, SamplerState.LinearClamp);
            Vector2 SheetSize = new Vector2(EffectSheet.Width, EffectSheet.Height);
            foreach (DarkCloud2AquariumFish ActiveFish in Aquarium.ArrayFish)
            {
                if (ActiveFish == null || ActiveFish.Mark == DarkCloud2AquariumFish.Marks.None)
                {
                    continue;
                }

                int SheetTop = 0;
                if (ActiveFish.Mark == DarkCloud2AquariumFish.Marks.Heart)
                {
                    SheetTop = MarkCellSize;
                }
                else if (ActiveFish.Mark == DarkCloud2AquariumFish.Marks.Note)
                {
                    SheetTop = 2 * MarkCellSize;
                }

                float Rise = MarkRise + MarkHop * (float)Math.Abs(Math.Sin(MathHelper.Pi / 16f * (ActiveFish.MarkTimer % 16)));
                AddSprite(ActiveFish.Position + new Vector3(0f, Rise, 0f), MarkSize, MarkSize, new Vector2(MarkSheetLeft, SheetTop) / SheetSize,
                    new Vector2(MarkSheetLeft + MarkCellSize, SheetTop + MarkCellSize) / SheetSize, Color.White * ActiveFish.MarkOpacity);
            }

            FlushSprites();
        }

        /// <summary>
        /// DrawEsaDropRoot: dashes from the held bait to the water.
        /// </summary>
        private void DrawDropLine(Vector3 FoodPosition)
        {
            BeginSprites(null, BlendState.AlphaBlend, SamplerState.PointClamp);
            for (float H = FoodPosition.Y; H > DarkCloud2AquariumFood.WaterHeight; H -= DropBoxStep)
            {
                AddSprite(new Vector3(FoodPosition.X, H, FoodPosition.Z), DropBoxWidth, DropBoxHeight, Vector2.Zero, Vector2.One, DropBoxColor);
            }

            FlushSprites();
        }

        /// <summary>
        /// The rippling surface over what is drawn so far, and the sky's reflection on it.
        /// </summary>
        private void DrawWater()
        {
            Vector3 Place = WaterPlace;
            if (CameraPosition.Y < WaterPlace.Y)
            {
                Place.Y = WaterSeenFromBelow;
            }

            Water.OwnerWorld = Matrix.CreateTranslation(Place);
            Water.Draw(Device, View, Projection, CameraPosition, LookPoint - CameraPosition, Frame.GetSceneCopy(Device));
            if (ReflectionPicture == null)
            {
                return;
            }

            Matrix WorldViewProjection = Water.OwnerWorld * View * Projection;
            for (int R = 0; R < WaterRows; ++R)
            {
                for (int C = 0; C < WaterColumns; ++C)
                {
                    Vector3 Position = Water.GetVertexPosition(R, C);
                    Vector2 Spot = GetScreenSpot(Position, WorldViewProjection) + Water.GetPictureShift(R, C) * ReflectionRate;
                    ArrayWaterVertex[C + R * WaterColumns] = new VertexPositionColorTexture(Position, Color.White * ReflectionOpacity, Spot);
                }
            }

            BeginSprites(ReflectionPicture, BlendState.AlphaBlend, SamplerState.LinearClamp);
            SpriteEffect.World = Water.OwnerWorld;
            foreach (EffectPass ActivePass in SpriteEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, ArrayWaterVertex, 0, ArrayWaterVertex.Length, ArrayWaterIndex, 0, ArrayWaterIndex.Length / 3);
            }
        }

        /// <summary>
        /// Where a point lands on the screen, 0 to 1 from its top left corner.
        /// </summary>
        private static Vector2 GetScreenSpot(Vector3 Position, Matrix WorldViewProjection)
        {
            Vector4 Clip = Vector4.Transform(new Vector4(Position, 1f), WorldViewProjection);
            return new Vector2(Clip.X / Clip.W * 0.5f + 0.5f, 0.5f - Clip.Y / Clip.W * 0.5f);
        }

        /// <summary>
        /// The glass walls the camera is in front of show what is behind them slightly larger.
        /// </summary>
        private void DrawGlass()
        {
            Texture2D Picture = Frame.GetSceneCopy(Device);
            if (CameraPosition.Z >= 21f)
            {
                DrawGlassWall(Picture, new Vector3(-33f, 0f, 21f), new Vector3(33f, 0f, 21f), new Vector3(0f, GlassMiddle, 21f), 1f);
            }

            if (CameraPosition.Z <= -21f)
            {
                DrawGlassWall(Picture, new Vector3(-33f, 0f, -21f), new Vector3(33f, 0f, -21f), new Vector3(0f, GlassMiddle, -21f), -1f);
            }

            if (CameraPosition.X >= 34f)
            {
                DrawGlassWall(Picture, new Vector3(33.2f, 0f, 21f), new Vector3(33.2f, 0f, -21f), new Vector3(34f, GlassMiddle, 0f), 1f);
            }

            if (CameraPosition.X <= -34f)
            {
                DrawGlassWall(Picture, new Vector3(-33.2f, 0f, 21f), new Vector3(-33.2f, 0f, -21f), new Vector3(-34f, GlassMiddle, 0f), -1f);
            }
        }

        /// <summary>
        /// A wall drawn flat on the screen, as the game's untextured depth keeps its picture straight; Side is 1 when Start is on the screen's left.
        /// </summary>
        private void DrawGlassWall(Texture2D Picture, Vector3 Start, Vector3 End, Vector3 Center, float Side)
        {
            Vector3 Shift = Vector3.Normalize(Center - CameraPosition) * GlassShift;
            Vector3 Top = new Vector3(0f, GlassTop, 0f);
            Vector3 Bottom = new Vector3(0f, GlassBottom, 0f);
            Vector3[] ArrayCorner = { Start + Top, End + Top, Start + Bottom, End + Bottom };
            Matrix ViewProjection = View * Projection;
            for (int C = 0; C < ArrayCorner.Length; ++C)
            {
                Vector4 Clip = Vector4.Transform(new Vector4(ArrayCorner[C], 1f), ViewProjection);
                Vector2 Inset = new Vector2(GlassInsetX * Side, GlassInsetY);
                if (C % 2 == 1)
                {
                    Inset.X = -Inset.X;
                }

                if (C >= 2)
                {
                    Inset.Y = -Inset.Y;
                }

                ArrayGlassVertex[C] = new VertexPositionTexture(new Vector3(Clip.X, Clip.Y, Clip.Z) / Clip.W,
                    GetScreenSpot(ArrayCorner[C] + Shift, ViewProjection) + Inset);
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.LinearClamp;
            SpriteEffect.World = Matrix.Identity;
            SpriteEffect.View = Matrix.Identity;
            SpriteEffect.Projection = Matrix.Identity;
            SpriteEffect.VertexColorEnabled = false;
            SpriteEffect.TextureEnabled = true;
            SpriteEffect.Texture = Picture;
            foreach (EffectPass ActivePass in SpriteEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayGlassVertex, 0, 2);
            }

            SpriteEffect.VertexColorEnabled = true;
        }

        public void Dispose()
        {
            foreach (Texture2D ActiveSheet in new Texture2D[] { Sheet, EffectSheet, ReflectionPicture })
            {
                if (ActiveSheet != null)
                {
                    ActiveSheet.Dispose();
                }
            }

            Frame.Release();
            Water.Dispose();
            SpriteEffect.Dispose();
            BubbleBlend.Dispose();
        }
    }
}
