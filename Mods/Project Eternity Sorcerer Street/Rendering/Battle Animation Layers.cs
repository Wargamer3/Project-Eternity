using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleAnimationLayers
    {
        private readonly AnimationScreen Screen;

        public BattleAnimationLayers(AnimationScreen Screen)
        {
            this.Screen = Screen;
        }

        public void BeginDraw(CustomSpriteBatch g)
        {
            g.End();
            RenderTargetBinding[] ArrayPreviousRenderTarget = GameScreen.GraphicsDevice.GetRenderTargets();
            Viewport Viewport = GameScreen.GraphicsDevice.Viewport;
            Matrix BatchScale = g.Scale;
            Matrix Placement = Screen.TransformationMatrix2D;
            g.Scale = Matrix.Identity;
            for (int L = 0; L < Screen.ListAnimationLayer.Count; L++)
            {
                AnimationClass.AnimationLayer Layer = Screen.ListAnimationLayer[L];
                for (int O = 0; O < Layer.ListVisibleObject.Count; O++)
                {
                    g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
                    Layer.ListVisibleObject[O].BeginDraw(g);
                    g.End();
                }
            }

            if (Screen.HorizontalMirror)
            {
                Screen.TransformationMatrix2D = Matrix.CreateTranslation(-Screen.AnimationOrigin.Position.X, 0, 0) * Matrix.CreateScale(-1, 1, 1)
                    * Matrix.CreateTranslation(Screen.AnimationOrigin.Position.X, 0, 0) * Placement;
            }

            Screen.TransformationMatrix2D *= BatchScale;

            for (int L = 0; L < Screen.ListAnimationLayer.BasicLayerCount; L++)
            {
                AnimationClass.AnimationLayer Layer = Screen.ListAnimationLayer[L];
                Screen.MatchLayerTarget(Layer, Viewport, true);
                GameScreen.GraphicsDevice.SetRenderTarget(Layer.renderTarget);
                GameScreen.GraphicsDevice.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, Color.Transparent, 1, 0);
                if (Screen.PresentedCard != null)
                {
                    Screen.PresentedCard.DrawCardMarkers(Layer, BatchScale);
                }

                DrawCardMarkers(g, Layer);
                Screen.DrawEffectLayer(g, Layer);
            }

            Screen.TransformationMatrix2D = Placement;
            g.Scale = BatchScale;
            GameScreen.GraphicsDevice.SetRenderTargets(ArrayPreviousRenderTarget);
            GameScreen.GraphicsDevice.Viewport = Viewport;
            g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
        }

        public void Draw(CustomSpriteBatch g)
        {
            Matrix Scale = g.Scale;
            g.End();
            g.Scale = Matrix.Identity;
            g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
            for (int L = Screen.ListAnimationLayer.BasicLayerCount - 1; L >= 0; L--)
            {
                g.Draw(Screen.ListAnimationLayer[L].renderTarget, Vector2.Zero, Color.White);
            }

            g.End();
            g.Scale = Scale;
            g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
        }

        private void DrawCardMarkers(CustomSpriteBatch g, AnimationClass.AnimationLayer Layer)
        {
            List<MarkerTimeline> ListMarker = new List<MarkerTimeline>();
            for (int M = 0; M < Layer.ListActiveMarker.Count; M++)
            {
                MarkerTimeline Marker = Layer.ListActiveMarker[M];
                if (Marker.MarkerType != PresentedCard.PresentedCardMarkerType && Marker.Sprite != null)
                {
                    ListMarker.Add(Marker);
                }
            }

            if (ListMarker.Count == 0)
            {
                return;
            }

            BeginLayerBatch(g, Layer);
            for (int M = 0; M < ListMarker.Count; M++)
            {
                DrawCardMarker(g, ListMarker[M]);
            }

            g.End();
        }

        private void BeginLayerBatch(CustomSpriteBatch g, AnimationClass.AnimationLayer Layer)
        {
            BlendState LayerBlendState = BlendState.AlphaBlend;
            if (Layer.LayerBlendState == AnimationClass.AnimationLayer.LayerBlendStates.Substract)
            {
                LayerBlendState = AnimationClass.NegativeBlendState;
            }

            g.Begin(SpriteSortMode.BackToFront, LayerBlendState, Layer.SamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Screen.TransformationMatrix2D);
        }

        private static void DrawCardMarker(CustomSpriteBatch g, MarkerTimeline Marker)
        {
            if (Marker.ScaleFactor.X < 0)
            {
                g.Draw(Marker.Sprite, Marker.Position, null, Color.White, 0, Vector2.Zero, new Vector2(-Marker.ScaleFactor.X, Marker.ScaleFactor.Y), SpriteEffects.FlipHorizontally, 1);
                return;
            }

            g.Draw(Marker.Sprite, Marker.Position, null, Color.White, 0, Vector2.Zero, Marker.ScaleFactor, SpriteEffects.None, 1);
        }
    }
}
