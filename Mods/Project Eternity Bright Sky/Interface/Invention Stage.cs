using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Max in the invention menu (LoadCharaCheck, IsCreateObject): he stands, thinks and shows what came of it, with the light over his head and the model of
    /// what he invented; in the photo menu he holds his camera.
    /// </summary>
    public class InventionStage
    {
        public enum Poses { Stand, Idea, Think, Success, Regret, Failure, Camera }

        private const string StandMotion = "立ち";
        private const string IdeaMotion = "考え";
        private const string ThinkMotion = "発明考え中";
        private const string ResultMotion = "結果";
        private const string CameraMotion = "カメラ立ち";
        private const string CameraNode = "ef00";
        private const string BlinkFace = "目パチ";
        private const string LaughFace = "わらい口あけ";
        private const string RegretBlinkFace = "くやし目パチ";
        private const string RegretFace = "くやし顔";

        /// <summary>
        /// The menu's own camera and its projection of 800 over the menus' frame.
        /// </summary>
        private const float CameraDistance = 100f;
        private const float MenuProjection = 800f;
        private const float MenuFrameWidth = 640f;
        private const float MenuFrameHeight = 448f;

        private static readonly Vector3 StandPosition = new Vector3(20f, -29f, 14f);
        private static readonly Vector3 PhotoPosition = new Vector3(15f, -29f, 14f);
        private static readonly Vector3 InventPosition = new Vector3(11f, -28f, 20f);
        private const float MaxTurn = -0.56f;
        private const float MoveRate = 4f;

        /// <summary>
        /// The light over Max: a shining bulb that hops, or a dark one that swells.
        /// </summary>
        private const float LightHeight = 34f;
        private const float LightTurn = 0.15707964f;
        private static readonly Vector3 SuccessLightShift = new Vector3(3f, 0f, 0f);
        private static readonly Vector3 FailureLightShift = new Vector3(-4f, -3f, 30f);
        private const float SwayStep = MathHelper.Pi / 46f;
        private const float HopStep = MathHelper.Pi / 22f;
        private const float SwellStep = MathHelper.Pi / 36f;
        private const float SwayReach = 2f;
        private const float HopReach = 5f;
        private const float HopLoss = 0.7f;
        private const float HopLimit = 3.3f;

        /// <summary>
        /// The invention's model: it grows in, wobbles less and less, and turns.
        /// </summary>
        private const float ItemWobble = 0.4f;
        private const float ItemWobbleStep = 0.02f;
        private const float ItemWobbleTurn = 0.10471976f;
        private const float ItemTurnStep = 0.01308997f;

        private readonly StoryEventCharacter[] ArrayCharacter;
        private readonly CharacterModel HeldCamera;
        private readonly CharacterModel SuccessLight;
        private readonly CharacterModel FailureLight;
        private Poses Pose;
        private Vector3 Position;
        private float SwayAngle;
        private float HopAngle;
        private float HopHeight;
        private CharacterModel ItemModel;
        private InventionRecipe ItemRecipe;
        private float ItemWobbleAmount;
        private int ItemFrames;

        /// <summary>
        /// ArrayCharacter has one character to each pose.
        /// </summary>
        public InventionStage(StoryEventCharacter[] ArrayCharacter, CharacterModel HeldCamera, CharacterModel SuccessLight, CharacterModel FailureLight)
        {
            this.ArrayCharacter = ArrayCharacter;
            this.HeldCamera = HeldCamera;
            this.SuccessLight = SuccessLight;
            this.FailureLight = FailureLight;
            Pose = Poses.Stand;
            Position = StandPosition;
            SwayAngle = 0f;
            HopAngle = 0f;
            HopHeight = HopReach;
            ItemModel = null;
            ItemRecipe = null;
            ItemWobbleAmount = 0f;
            ItemFrames = 0;
        }

        public void SetPose(Poses NewPose, bool HasAlbum)
        {
            Pose = NewPose;
            StoryEventCharacter ActiveCharacter = ArrayCharacter[(int)Pose];
            if (ActiveCharacter == null)
            {
                return;
            }

            ActiveCharacter.StopTextureAnimations();
            ActiveCharacter.SetLight(false, new Vector3(CharacterModel.FullIntensity));
            switch (Pose)
            {
                case Poses.Stand:
                    ActiveCharacter.SetMotion(StandMotion, 0, StoryEventObject.OwnStep);
                    break;

                case Poses.Idea:
                    ActiveCharacter.SetMotion(IdeaMotion, 0, StoryEventObject.OwnStep);
                    break;

                case Poses.Think:
                    ActiveCharacter.SetMotion(ThinkMotion, 0, StoryEventObject.OwnStep);
                    break;

                case Poses.Success:
                    ActiveCharacter.SetMotion(ResultMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
                    ActiveCharacter.SetTextureAnimation(BlinkFace, true);
                    ActiveCharacter.SetTextureAnimation(LaughFace, true);
                    break;

                case Poses.Regret:
                case Poses.Failure:
                    ActiveCharacter.SetMotion(ResultMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
                    ActiveCharacter.SetTextureAnimation(RegretBlinkFace, true);
                    ActiveCharacter.SetTextureAnimation(RegretFace, true);
                    break;

                case Poses.Camera:
                    ActiveCharacter.SetMotion(CameraMotion, 0, StoryEventObject.OwnStep);
                    Position = StandPosition;
                    if (!HasAlbum)
                    {
                        Position = PhotoPosition;
                    }
                    break;
            }

            SwayAngle = 0f;
            HopAngle = 0f;
            HopHeight = HopReach;
        }

        /// <summary>
        /// The model of an invention, turning beside Max until it is taken away with null.
        /// </summary>
        public void ShowItem(CharacterModel NewItemModel, InventionRecipe NewItemRecipe)
        {
            ItemModel = NewItemModel;
            ItemRecipe = NewItemRecipe;
            ItemFrames = 0;
            if (ItemRecipe != null)
            {
                ItemWobbleAmount = ItemWobble * ItemRecipe.ModelScale;
            }
        }

        /// <summary>
        /// A frame of the menu.
        /// </summary>
        public void StepFrame()
        {
            if (Pose != Poses.Camera)
            {
                Vector3 Goal = StandPosition;
                if (Pose != Poses.Stand && Pose != Poses.Idea)
                {
                    Goal = InventPosition;
                }

                Position += (Goal - Position) / MoveRate;
            }

            if (Pose == Poses.Success)
            {
                SwayAngle += SwayStep;
                HopAngle += HopStep;
                if (HopAngle >= MathHelper.Pi)
                {
                    HopAngle = 0f;
                    HopHeight -= HopLoss;
                    if (HopHeight <= HopLimit)
                    {
                        HopHeight = HopReach;
                    }
                }
            }
            else
            {
                HopAngle += SwellStep;
            }

            ++ItemFrames;
            ItemWobbleAmount = Math.Max(0f, ItemWobbleAmount - ItemWobbleStep);
        }

        /// <summary>
        /// A tick of Max's motion.
        /// </summary>
        public void StepCharacter(ActionSounds Sounds)
        {
            StoryEventCharacter ActiveCharacter = ArrayCharacter[(int)Pose];
            if (ActiveCharacter != null)
            {
                ActiveCharacter.Step(Sounds);
            }
        }

        private static Matrix GetView()
        {
            return Matrix.CreateLookAt(new Vector3(0f, 0f, CameraDistance), new Vector3(0f, 0f, -CameraDistance), Vector3.Up);
        }

        private static Matrix GetProjection()
        {
            return Matrix.CreatePerspective(MenuFrameWidth / MenuProjection, MenuFrameHeight / MenuProjection, 1f, 1000f);
        }

        private static void Prepare(GraphicsDevice g)
        {
            g.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            g.BlendState = BlendState.AlphaBlend;
            g.DepthStencilState = DepthStencilState.Default;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearWrap;
        }

        public void DrawItem(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            if (ItemModel == null)
            {
                return;
            }

            Prepare(g);
            float Scale = ItemRecipe.ModelScale + ItemWobbleAmount * (float)Math.Sin(ItemWobbleTurn * ItemFrames);
            Matrix World = Matrix.CreateScale(Scale) * Matrix.CreateRotationY(ItemTurnStep * ItemFrames) * Matrix.CreateTranslation(ItemRecipe.ModelPosition);
            ItemModel.SetColor(new Vector3(CharacterModel.FullIntensity));
            ItemModel.SetUnlit();
            ItemModel.Draw(g, gameTime, ModelEffect, GetView(), GetProjection(), World, 1f);
        }

        public void DrawMax(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, DungeonLighting Lighting, float Opacity)
        {
            StoryEventCharacter ActiveCharacter = ArrayCharacter[(int)Pose];
            if (ActiveCharacter == null)
            {
                return;
            }

            Prepare(g);
            DrawLight(g, gameTime, ModelEffect);
            ActiveCharacter.SetPosition(Position);
            ActiveCharacter.SetRotation(new Vector3(0f, MaxTurn, 0f));
            ActiveCharacter.SetOpacity(Opacity);
            ActiveCharacter.Draw(g, gameTime, ModelEffect, GetView(), GetProjection(), Lighting);
            if (Pose == Poses.Camera && HeldCamera != null)
            {
                HeldCamera.SetColor(new Vector3(CharacterModel.FullIntensity));
                HeldCamera.SetUnlit();
                HeldCamera.Draw(g, gameTime, ModelEffect, GetView(), GetProjection(), ActiveCharacter.GetNodeWorld(CameraNode), Opacity);
            }
        }

        private void DrawLight(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            Vector3 LightPosition = Position + new Vector3(0f, LightHeight, 0f);
            CharacterModel Light = FailureLight;
            Vector3 Scale = new Vector3(0.6f + 0.2f * (float)Math.Sin(HopAngle));
            if (Pose == Poses.Success)
            {
                Light = SuccessLight;
                float Hop = (float)Math.Sin(HopAngle);
                LightPosition += SuccessLightShift + new Vector3(SwayReach * (float)Math.Sin(SwayAngle), HopHeight * Hop, 0f);
                Scale = new Vector3(1f, 0.6f + 0.4f * Hop, 1f);
            }
            else if (Pose == Poses.Failure || Pose == Poses.Regret)
            {
                LightPosition += FailureLightShift;
            }
            else
            {
                return;
            }

            if (Light == null)
            {
                return;
            }

            Light.SetColor(new Vector3(CharacterModel.FullIntensity));
            Light.SetUnlit();
            Matrix World = Matrix.CreateScale(Scale) * Matrix.CreateRotationY(LightTurn) * Matrix.CreateTranslation(LightPosition);
            Light.Draw(g, gameTime, ModelEffect, GetView(), GetProjection(), World, 1f);
        }
    }
}
