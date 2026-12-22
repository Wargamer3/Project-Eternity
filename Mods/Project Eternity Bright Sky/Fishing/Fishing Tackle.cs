using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What hangs from the rod, as FishLineDraw and FishingDrawFish show it: the line, the float, the hook with its bait, and the fish. They are
    /// drawn twice, the part under the water before it and the part above after it.
    /// </summary>
    public class FishingTackle
    {
        private static readonly Color LineColor = new Color(128, 128, 128);

        /// <summary>
        /// How a landed fish hangs from the hook.
        /// </summary>
        private static readonly Vector3 LandedRotation = new Vector3(-1.57f, 1.57f, 0f);

        public readonly CharacterModel HookModel;
        public readonly CharacterModel FloatModel;

        /// <summary>
        /// The item on the hook, or null.
        /// </summary>
        public CharacterModel BaitModel;

        private readonly BasicEffect LineEffect;
        private readonly VertexPositionColor[] ArrayVertex;

        public FishingTackle(GraphicsDevice g, CharacterModel HookModel, CharacterModel FloatModel)
        {
            this.HookModel = HookModel;
            this.FloatModel = FloatModel;
            BaitModel = null;
            LineEffect = new BasicEffect(g);
            LineEffect.VertexColorEnabled = true;
            LineEffect.LightingEnabled = false;
            LineEffect.TextureEnabled = false;
            LineEffect.World = Matrix.Identity;
            ArrayVertex = new VertexPositionColor[(FishingLine.PointCount - 1) * 2];
        }

        public void Dispose()
        {
            LineEffect.Dispose();
        }

        public void DrawUnderWater(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting,
            FishingAngler Angler)
        {
            if (Angler.LandedFish != null)
            {
                DrawLandedFish(g, gameTime, ModelEffect, View, Projection, Lighting, Angler);
            }

            if (!Angler.Spot.IsUnderWaterDrawn)
            {
                return;
            }

            if (Angler.LandedFish == null)
            {
                foreach (Fish ActiveFish in Angler.Spot.ListFish)
                {
                    if (!ActiveFish.IsGone)
                    {
                        ActiveFish.Shadow.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
                    }
                }
            }

            DrawLine(g, gameTime, ModelEffect, View, Projection, Lighting, Angler, false);
        }

        public void DrawAboveWater(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting,
            FishingAngler Angler)
        {
            DrawLine(g, gameTime, ModelEffect, View, Projection, Lighting, Angler, true);
        }

        private static void DrawLandedFish(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection,
            DungeonLighting Lighting, FishingAngler Angler)
        {
            DungeonEventCharacter LandedCharacter = Angler.LandedFish.LandedCharacter;
            if (LandedCharacter == null || LandedCharacter.ActiveModel == null || Angler.LandedFish.IsGone)
            {
                return;
            }

            Matrix World = Matrix.CreateScale(LandedCharacter.Scale) * Matrix.CreateRotationX(LandedRotation.X) * Matrix.CreateRotationY(LandedRotation.Y)
                * Angler.Line.GetHookWorld();
            LandedCharacter.Pose();
            DrawModel(g, gameTime, ModelEffect, View, Projection, Lighting, LandedCharacter.ActiveModel, World);
        }

        private void DrawLine(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting,
            FishingAngler Angler, bool IsAbove)
        {
            FishingLine Line = Angler.Line;
            float WaterLevel = Angler.Spot.WaterLevel;
            int VertexCount = 0;
            for (int P = 1; P < FishingLine.PointCount; ++P)
            {
                if (Line.ArrayPoint[P].Y > WaterLevel != IsAbove)
                {
                    continue;
                }

                ArrayVertex[VertexCount] = new VertexPositionColor(Line.ArrayPoint[P - 1], LineColor);
                ArrayVertex[VertexCount + 1] = new VertexPositionColor(Line.ArrayPoint[P], LineColor);
                VertexCount += 2;
            }

            if (VertexCount > 0)
            {
                LineEffect.View = View;
                LineEffect.Projection = Projection;
                foreach (EffectPass ActivePass in LineEffect.CurrentTechnique.Passes)
                {
                    ActivePass.Apply();
                    g.DrawUserPrimitives(PrimitiveType.LineList, ArrayVertex, 0, VertexCount / 2);
                }
            }

            if (FloatModel != null && Line.GetFloatTop() > WaterLevel == IsAbove)
            {
                FloatModel.Pose(0, 0f, false);
                DrawModel(g, gameTime, ModelEffect, View, Projection, Lighting, FloatModel, Line.GetFloatWorld());
            }

            if (Line.GetHookTop() > WaterLevel != IsAbove)
            {
                return;
            }

            if (HookModel != null)
            {
                HookModel.Pose(0, 0f, false);
                DrawModel(g, gameTime, ModelEffect, View, Projection, Lighting, HookModel, Line.GetHookWorld());
            }

            if (BaitModel != null && Angler.Spot.Bait != FishingBait.NoBait)
            {
                BaitModel.Pose(0, 0f, false);
                DrawModel(g, gameTime, ModelEffect, View, Projection, Lighting, BaitModel, Line.GetBaitWorld());
            }
        }

        private static void DrawModel(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting,
            CharacterModel DrawnModel, Matrix World)
        {
            DrawnModel.SetLighting(Lighting, Lighting.Ambient, World);
            DrawnModel.Draw(g, gameTime, ModelEffect, View, Projection, World, 1f);
            DrawnModel.SetUnlit();
        }
    }
}
