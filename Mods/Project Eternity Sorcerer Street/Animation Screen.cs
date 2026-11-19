using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class AnimationScreen : AnimationLooped
    {
        public bool HorizontalMirror;
        public BattleCreatureInfo Defender;
        public int OriginalHP;
        public bool ApplyTimelineDamage;
        public bool DrawSceneCard;
        public bool HasSceneTracks;
        public Card PresentationItem;
        public BattleCreatureInfo ItemRecipient;
        public bool ItemSourceOnRight;
        public bool IsNativeDrawPresentation;
        public bool IsNativeCardPresentation;
        public CardBook PresentationBook;
        public Action DelayedDrawMessage;
        public bool IsDisplacementPresentation;

        private SimpleAnimation SceneCard;
        private SpriteBatch SceneCards;
        private BookCoverBinding BookCoverBinding;

        public AnimationScreen(string AnimationPath, BattleCreatureInfo Defender, bool HorizontalMirror, bool NativeCardPresentation = false)
            : base(AnimationPath)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            IsOnTop = false;

            ApplyTimelineDamage = true;
            DrawSceneCard = true;

            this.Defender = Defender;
            this.HorizontalMirror = HorizontalMirror;

            IsNativeDrawPresentation = IsNativeDrawPath(AnimationPath);
            IsDisplacementPresentation = IsDisplacementPath(AnimationPath);
            IsNativeCardPresentation = NativeCardPresentation || IsNativeDrawPresentation || IsDisplacementPresentation || IsDiscardOrRecyclingPath(AnimationPath);

            OriginalHP = Defender.FinalHP;
        }

        public override void Load()
        {
            LoadCoreTimelines();
            base.Load();
            HasSceneTracks = BasicLayersHaveSceneTracks();
            if (HasSceneTracks)
            {
                ApplyTimelineDamage = false;
            }

            InitRessources();
            AssignCreatureCardToMarkers();
            CreateLayerTargets();

            List<MarkerTimeline> ListItemMarker = new List<MarkerTimeline>();
            CollectBasicLayerItemMarkers(ListItemMarker);
            if (ListItemMarker.Count > 0 && PresentationItem == null)
            {
                throw new InvalidOperationException("Item marker tracks require a retained presentation item.");
            }
            if (PresentationItem != null)
            {
                BindPresentationItem(ListItemMarker);
            }
            if (IsNativeDrawPresentation && PresentationItem == null && PresentationBook != null)
            {
                BindBookCover();
            }
        }

        public void DamageEnemyCreature(int Damage)
        {
            if (ApplyTimelineDamage)
            {
                Defender.ReceiveDamage(Damage);
            }
        }

        public void BindSceneCard(SimpleAnimation Card)
        {
            if (Card == null)
            {
                throw new ArgumentNullException(nameof(Card));
            }
            SceneCard = Card;
            SceneCards = new SpriteBatch(GraphicsDevice);
        }

        public override void Update(GameTime gameTime)
        {
            if (ApplyTimelineDamage)
            {
                base.Update(gameTime);
                return;
            }
            if (HasLooped)
            {
                return;
            }
            if (ActiveKeyFrame == BattleDrawMessage.StartFrame && DelayedDrawMessage != null)
            {
                DelayedDrawMessage();
            }
            if (IsDisplacementPresentation && ActiveKeyFrame == 40)
            {
                Defender.HideBattleCard = true;
            }

            UpdateKeyFrame(ActiveKeyFrame++);
            int End = LoopEnd;
            for (int L = 0; L < ListAnimationLayer.BasicLayerCount; L++)
            {
                End = Math.Max(End, SceneEndFrame(ListAnimationLayer[L]));
            }
            if (ActiveKeyFrame > End)
            {
                HasLooped = true;
            }
        }

        internal IEnumerable<FMODSound> DetachFullLengthSounds()
        {
            List<SFX> ListFullLength = new List<SFX>();
            for (int S = 0; S < ListActiveSFX.Count; S++)
            {
                SFX Sound = ListActiveSFX[S];
                if (Sound.Length < 0 && !Sound.Loop)
                {
                    ListFullLength.Add(Sound);
                }
            }

            List<FMODSound> ListDetached = new List<FMODSound>();
            for (int S = 0; S < ListFullLength.Count; S++)
            {
                SFX Sound = ListFullLength[S];
                if (Sound.SFXSound != null)
                {
                    ListDetached.Add(Sound.SFXSound);
                    Sound.SFXSound = null;
                }
                ListActiveSFX.Remove(Sound);
            }
            return ListDetached;
        }

        public override void Unload()
        {
            try
            {
                base.Unload();
            }
            finally
            {
                if (BookCoverBinding != null)
                {
                    BookCoverBinding.Dispose();
                }
                BookCoverBinding = null;
            }

            HashSet<FMODSound> ListSound = new HashSet<FMODSound>();
            for (int S = 0; S < ListActiveSFX.Count; S++)
            {
                if (ListActiveSFX[S].SFXSound != null)
                {
                    ListSound.Add(ListActiveSFX[S].SFXSound);
                }
            }
            if (ListAnimationLayer != null)
            {
                for (int L = 0; L < ListAnimationLayer.Count; L++)
                {
                    ReleaseLayerSounds(ListAnimationLayer[L], ListSound);
                }
            }
            foreach (FMODSound Sound in ListSound)
            {
                Sound.Stop();
                SoundSystem.ReleaseSound(Sound);
            }
            ListActiveSFX.Clear();

            if (SceneCards != null)
            {
                SceneCards.Dispose();
            }
            SceneCards = null;
            if (ListAnimationLayer != null)
            {
                for (int L = 0; L < ListAnimationLayer.Count; L++)
                {
                    if (ListAnimationLayer[L].renderTarget != null)
                    {
                        ListAnimationLayer[L].renderTarget.Dispose();
                    }
                }
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            if (HasSceneTracks && SceneCard != null)
            {
                BeginDrawScene(g);
                return;
            }

            for (int L = 0; L < ListAnimationLayer.Count; L++)
            {
                AnimationLayer Layer = ListAnimationLayer[L];
                for (int O = 0; O < Layer.ListVisibleObject.Count; O++)
                {
                    Layer.ListVisibleObject[O].BeginDraw(g);
                }
            }

            g.End();
            if (ActiveCharacterSprite != null && ActiveCharacterSprite.IsAnimated)
            {
                ActiveCharacterSprite.ActiveAnimation.BeginDraw(g);
            }

            RenderTargetBinding[] Targets = GraphicsDevice.GetRenderTargets();
            Viewport Viewport = GraphicsDevice.Viewport;
            try
            {
                for (int L = 0; L < ListAnimationLayer.Count; L++)
                {
                    AnimationLayer Layer = ListAnimationLayer[L];
                    MatchLayerTarget(Layer, Viewport, false);
                    GraphicsDevice.SetRenderTarget(Layer.renderTarget);
                    GraphicsDevice.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, Color.Transparent, 1, 0);
                    BeginLayerBatch(g, Layer);
                    for (int M = 0; M < Layer.ListActiveMarker.Count; M++)
                    {
                        DrawBattleMarker(g, Layer.ListActiveMarker[M]);
                    }
                    g.End();
                    DrawLayer(g, Layer, false, false, null, true);
                }
            }
            finally
            {
                GraphicsDevice.SetRenderTargets(Targets);
                GraphicsDevice.Viewport = Viewport;
            }

            g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (HasSceneTracks && SceneCard != null)
            {
                DrawSceneTargets(g);
                return;
            }

            for (int L = ListAnimationLayer.Count - 1; L >= 0; --L)
            {
                AnimationLayer Layer = ListAnimationLayer[L];
                if (Layer.ListPolygonCutter.Count > 0)
                {
                    PolygonEffect.Texture = Layer.renderTarget;
                    PolygonEffect.CurrentTechnique.Passes[0].Apply();
                    GraphicsDevice.RasterizerState = RasterizerState.CullNone;
                    for (int P = 0; P < Layer.ListPolygonCutter.Count; P++)
                    {
                        Layer.ListPolygonCutter[P].Draw(g, false);
                    }
                }
                else if (HorizontalMirror)
                {
                    g.Draw(Layer.renderTarget, new Vector2(Constants.Width / 2, Constants.Height / 2), null, Color.White, 0, new Vector2(Constants.Width / 2, Constants.Height / 2), 1, SpriteEffects.FlipHorizontally, 0);
                }
                else
                {
                    g.Draw(Layer.renderTarget, Vector2.Zero, Color.White);
                }
            }
        }

        private void LoadCoreTimelines()
        {
            foreach (KeyValuePair<string, Timeline> TimelineEntry in LoadTimelines(typeof(CoreTimeline)))
            {
                if (TimelineEntry.Value is AnimationOriginTimeline)
                {
                    continue;
                }
                DicTimeline.Add(TimelineEntry.Key, TimelineEntry.Value);
            }
            DicTimeline.Add("Damage", new SorcererStreetDamageTimeline(this, Content));
        }

        private bool BasicLayersHaveSceneTracks()
        {
            for (int L = 0; L < ListAnimationLayer.BasicLayerCount; L++)
            {
                if (LayerHasSceneTracks(ListAnimationLayer[L]))
                {
                    return true;
                }
            }
            return false;
        }

        private void AssignCreatureCardToMarkers()
        {
            for (int L = ListAnimationLayer.Count - 1; L >= 0; --L)
            {
                foreach (List<Timeline> ListTimeline in ListAnimationLayer[L].DicTimelineEvent.Values)
                {
                    for (int T = 0; T < ListTimeline.Count; T++)
                    {
                        if (!(ListTimeline[T] is MarkerTimeline))
                        {
                            continue;
                        }
                        MarkerTimeline Marker = (MarkerTimeline)ListTimeline[T];
                        if (Marker.MarkerType != "Item")
                        {
                            Marker.Sprite = Defender.Creature.sprCard;
                        }
                    }
                }
            }
        }

        private void CreateLayerTargets()
        {
            for (int L = ListAnimationLayer.Count - 1; L >= 0; --L)
            {
                ListAnimationLayer[L].renderTarget = new RenderTarget2D(GraphicsDevice, GraphicsDevice.PresentationParameters.BackBufferWidth, GraphicsDevice.PresentationParameters.BackBufferHeight, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8);
            }
        }

        private void BindPresentationItem(List<MarkerTimeline> ListItemMarker)
        {
            if (ListItemMarker.Count == 0 && !IsNativeCardPresentation)
            {
                throw new InvalidOperationException("Item presentation is missing its Item marker.");
            }

            Texture2D Sprite = PresentationItem.sprCard;
            if (Sprite == null)
            {
                Sprite = Content.Load<Texture2D>("Sorcerer Street/" + CardFolder(PresentationItem) + PresentationItem.Path);
            }
            if (IsNativeCardPresentation)
            {
                List<IEffectTextureBindings> ListBinding = new List<IEffectTextureBindings>();
                CollectBasicLayerBindings(ListBinding);
                for (int B = 0; B < ListBinding.Count; B++)
                {
                    ListBinding[B].BindMaterialTexture("OMOTE.png", Sprite);
                }
            }

            Vector2 Source = BattleCardCenter(Defender, ItemSourceOnRight);
            Vector2 Destination = Source;
            if (ItemRecipient != null)
            {
                Destination = BattleCardCenter(ItemRecipient, !ItemSourceOnRight);
            }
            float StandingScale = 1f;
            if (Defender.Animation != null)
            {
                StandingScale = Defender.Animation.Scale.X;
            }
            float Scale = Defender.Creature.sprCard.Width * StandingScale / Sprite.Width;
            for (int M = 0; M < ListItemMarker.Count; M++)
            {
                MarkerTimeline Marker = ListItemMarker[M];
                Marker.Sprite = Sprite;
                foreach (VisibleAnimationObjectKeyFrame Frame in Marker.DicAnimationKeyFrame.Values)
                {
                    Frame.Position = Source + (Destination - Source) * (Frame.Position.X / 1000f) + new Vector2(0, Frame.Position.Y);
                    Frame.ScaleFactor *= Scale;
                }
            }
        }

        private void BindBookCover()
        {
            BookCoverBinding = new BookCoverBinding(GraphicsDevice, PresentationBook, Content.RootDirectory);
            try
            {
                List<IEffectTextureBindings> ListBinding = new List<IEffectTextureBindings>();
                CollectBasicLayerBindings(ListBinding);
                for (int B = 0; B < ListBinding.Count; B++)
                {
                    BookCoverBinding.Apply(ListBinding[B]);
                }
            }
            catch
            {
                BookCoverBinding.Dispose();
                BookCoverBinding = null;
                throw;
            }
        }

        private void CollectBasicLayerItemMarkers(List<MarkerTimeline> ListItemMarker)
        {
            for (int L = 0; L < ListAnimationLayer.BasicLayerCount; L++)
            {
                CollectItemMarkers(ListAnimationLayer[L], ListItemMarker);
            }
        }

        private void CollectBasicLayerBindings(List<IEffectTextureBindings> ListBinding)
        {
            for (int L = 0; L < ListAnimationLayer.BasicLayerCount; L++)
            {
                CollectEffectBindings(ListAnimationLayer[L], ListBinding);
            }
        }

        private static void CollectItemMarkers(AnimationLayer Layer, List<MarkerTimeline> ListItemMarker)
        {
            foreach (List<Timeline> ListTimeline in Layer.DicTimelineEvent.Values)
            {
                for (int T = 0; T < ListTimeline.Count; T++)
                {
                    if (!(ListTimeline[T] is MarkerTimeline))
                    {
                        continue;
                    }
                    MarkerTimeline Marker = (MarkerTimeline)ListTimeline[T];
                    if (Marker.MarkerType == "Item")
                    {
                        ListItemMarker.Add(Marker);
                    }
                }
            }
            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                CollectItemMarkers(Layer.ListChildren[C], ListItemMarker);
            }
        }

        private static void CollectEffectBindings(AnimationLayer Layer, List<IEffectTextureBindings> ListBinding)
        {
            foreach (List<Timeline> ListTimeline in Layer.DicTimelineEvent.Values)
            {
                for (int T = 0; T < ListTimeline.Count; T++)
                {
                    if (!(ListTimeline[T] is IEffectTextureBindings))
                    {
                        continue;
                    }
                    ListBinding.Add((IEffectTextureBindings)ListTimeline[T]);
                }
            }
            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                CollectEffectBindings(Layer.ListChildren[C], ListBinding);
            }
        }

        private static void CollectActiveItemMarkers(AnimationLayer Layer, List<MarkerTimeline> ListMarker)
        {
            for (int M = 0; M < Layer.ListActiveMarker.Count; M++)
            {
                MarkerTimeline Marker = Layer.ListActiveMarker[M];
                if (Marker.MarkerType == "Item")
                {
                    ListMarker.Add(Marker);
                }
            }
            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                CollectActiveItemMarkers(Layer.ListChildren[C], ListMarker);
            }
        }

        private static bool LayerHasSceneTracks(AnimationLayer Layer)
        {
            foreach (List<Timeline> ListTimeline in Layer.DicTimelineEvent.Values)
            {
                for (int T = 0; T < ListTimeline.Count; T++)
                {
                    if (!(ListTimeline[T] is VisibleTimeline))
                    {
                        continue;
                    }
                    VisibleTimeline Track = (VisibleTimeline)ListTimeline[T];
                    if (Track.HasSceneRendering)
                    {
                        return true;
                    }
                }
            }
            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                if (LayerHasSceneTracks(Layer.ListChildren[C]))
                {
                    return true;
                }
            }
            return false;
        }

        private static int SceneEndFrame(AnimationLayer Layer)
        {
            bool Found = false;
            int End = 0;
            foreach (List<Timeline> ListTimeline in Layer.DicTimelineEvent.Values)
            {
                for (int T = 0; T < ListTimeline.Count; T++)
                {
                    if (!(ListTimeline[T] is VisibleTimeline))
                    {
                        continue;
                    }
                    VisibleTimeline Track = (VisibleTimeline)ListTimeline[T];
                    if (!Found || Track.DeathFrame > End)
                    {
                        End = Track.DeathFrame;
                        Found = true;
                    }
                }
            }
            if (!Found)
            {
                End = 0;
            }
            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                End = Math.Max(End, SceneEndFrame(Layer.ListChildren[C]));
            }
            return End;
        }

        private static void ReleaseLayerSounds(AnimationLayer Layer, HashSet<FMODSound> ListSound)
        {
            foreach (List<Timeline> ListTimeline in Layer.DicTimelineEvent.Values)
            {
                for (int T = 0; T < ListTimeline.Count; T++)
                {
                    if (!(ListTimeline[T] is SFXTimeline))
                    {
                        continue;
                    }
                    SFXTimeline Track = (SFXTimeline)ListTimeline[T];
                    foreach (AnimationObjectKeyFrame Frame in Track.DicAnimationKeyFrame.Values)
                    {
                        SFXTimeline.SFXKeyFrame Key = (SFXTimeline.SFXKeyFrame)Frame;
                        if (Key.SFX.SFXSound != null)
                        {
                            ListSound.Add(Key.SFX.SFXSound);
                        }
                        Key.SFX.SFXSound = null;
                    }
                }
            }
            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                ReleaseLayerSounds(Layer.ListChildren[C], ListSound);
            }
        }

        private static Vector2 BattleCardCenter(BattleCreatureInfo Creature, bool OnRight)
        {
            SimpleAnimation Card = Creature.Animation;
            Vector2 Size = new Vector2(Creature.Creature.sprCard.Width, Creature.Creature.sprCard.Height);
            if (Card != null && !Card.IsAnimated)
            {
                return Card.Position + Vector2.Transform((Size * 0.5f - Card.Origin) * Card.Scale, Matrix.CreateRotationZ(Card.Angle));
            }

            float X = Constants.Width / 9;
            if (OnRight)
            {
                X = Constants.Width - Size.X - Constants.Width / 9;
            }
            return new Vector2(X, Constants.Height / 12) + Size * 0.5f;
        }

        private static string CardFolder(Card Item)
        {
            if (Item is CreatureCard)
            {
                return "Creature Cards/";
            }
            if (Item is SpellCard)
            {
                return "Spell Cards/";
            }
            return "Item Cards/";
        }

        private void BeginDrawScene(CustomSpriteBatch g)
        {
            g.End();
            RenderTargetBinding[] Targets = GraphicsDevice.GetRenderTargets();
            Viewport Viewport = GraphicsDevice.Viewport;
            Matrix BatchScale = g.Scale;
            Matrix Placement = TransformationMatrix2D;
            try
            {
                g.Scale = Matrix.Identity;
                for (int L = 0; L < ListAnimationLayer.Count; L++)
                {
                    AnimationLayer Layer = ListAnimationLayer[L];
                    for (int O = 0; O < Layer.ListVisibleObject.Count; O++)
                    {
                        g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
                        Layer.ListVisibleObject[O].BeginDraw(g);
                        g.End();
                    }
                }
                if (HorizontalMirror)
                {
                    TransformationMatrix2D = Matrix.CreateTranslation(-AnimationOrigin.Position.X, 0, 0) * Matrix.CreateScale(-1, 1, 1) * Matrix.CreateTranslation(AnimationOrigin.Position.X, 0,
                        0) * Placement;
                }
                TransformationMatrix2D *= BatchScale;

                for (int L = 0; L < ListAnimationLayer.BasicLayerCount; L++)
                {
                    AnimationLayer Layer = ListAnimationLayer[L];
                    MatchLayerTarget(Layer, Viewport, true);
                    GraphicsDevice.SetRenderTarget(Layer.renderTarget);
                    GraphicsDevice.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, Color.Transparent, 1, 0);
                    if (L == 0 && DrawSceneCard)
                    {
                        DrawStandingCard(BatchScale);
                    }
                    DrawSceneItems(Layer, BatchScale);
                    DrawLayer(g, Layer, false, false, null, true);
                }
            }
            finally
            {
                TransformationMatrix2D = Placement;
                g.Scale = BatchScale;
                GraphicsDevice.SetRenderTargets(Targets);
                GraphicsDevice.Viewport = Viewport;
                g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
            }
        }

        private void DrawStandingCard(Matrix BatchScale)
        {
            SceneCards.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, null, null, null, null, BatchScale);
            SceneCards.Draw(Defender.Creature.sprCard, SceneCard.Position, null, Color.White, SceneCard.Angle, SceneCard.Origin, SceneCard.Scale, SpriteEffects.None, 0);
            SceneCards.End();
        }

        private void DrawSceneItems(AnimationLayer Layer, Matrix BatchScale)
        {
            List<MarkerTimeline> ListMarker = new List<MarkerTimeline>();
            CollectActiveItemMarkers(Layer, ListMarker);
            if (PresentationItem == null || ListMarker.Count == 0)
            {
                return;
            }

            SceneCards.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, null, null, null, null, BatchScale);
            for (int M = 0; M < ListMarker.Count; M++)
            {
                MarkerTimeline Marker = ListMarker[M];
                SceneCards.Draw(Marker.Sprite, Marker.Position, null, Color.White * (Marker.Alpha / 255f), Marker.Angle, new Vector2(Marker.Sprite.Width, Marker.Sprite.Height) * 0.5f, Marker.ScaleFactor, SpriteEffects.None, 0);
            }
            SceneCards.End();
        }

        private void DrawSceneTargets(CustomSpriteBatch g)
        {
            Matrix Scale = g.Scale;
            g.End();
            try
            {
                g.Scale = Matrix.Identity;
                g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
                for (int L = ListAnimationLayer.BasicLayerCount - 1; L >= 0; L--)
                {
                    g.Draw(ListAnimationLayer[L].renderTarget, Vector2.Zero, Color.White);
                }
                g.End();
            }
            finally
            {
                g.Scale = Scale;
                g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
            }
        }

        private void MatchLayerTarget(AnimationLayer Layer, Viewport Viewport, bool ReplaceDisposedTarget)
        {
            RenderTarget2D Target = Layer.renderTarget;
            bool Replace = false;
            if (ReplaceDisposedTarget && Target.IsDisposed)
            {
                Replace = true;
            }
            else if (Target.Width != Viewport.Width || Target.Height != Viewport.Height)
            {
                Replace = true;
            }
            if (!Replace)
            {
                return;
            }

            Target.Dispose();
            Layer.renderTarget = new RenderTarget2D(GraphicsDevice, Viewport.Width, Viewport.Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8);
        }

        private void BeginLayerBatch(CustomSpriteBatch g, AnimationLayer Layer)
        {
            if (Layer.LayerBlendState == AnimationLayer.LayerBlendStates.Add)
            {
                g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, Layer.SamplerState, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, TransformationMatrix2D);
                return;
            }
            if (Layer.LayerBlendState == AnimationLayer.LayerBlendStates.Substract)
            {
                g.Begin(SpriteSortMode.BackToFront, NegativeBlendState, Layer.SamplerState, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, TransformationMatrix2D);
            }
        }

        private static void DrawBattleMarker(CustomSpriteBatch g, MarkerTimeline Marker)
        {
            if (Marker.Sprite == null)
            {
                return;
            }
            if (Marker.MarkerType == "Item")
            {
                g.Draw(Marker.Sprite, Marker.Position, null, Color.White * (Marker.Alpha / 255f), Marker.Angle, new Vector2(Marker.Sprite.Width, Marker.Sprite.Height) * 0.5f, Marker.ScaleFactor, SpriteEffects.None, 1);
                return;
            }
            if (Marker.ScaleFactor.X < 0)
            {
                g.Draw(Marker.Sprite, Marker.Position, null, Color.White, 0, Vector2.Zero, new Vector2(-Marker.ScaleFactor.X, Marker.ScaleFactor.Y), SpriteEffects.FlipHorizontally, 1);
                return;
            }
            g.Draw(Marker.Sprite, Marker.Position, null, Color.White, 0, Vector2.Zero, Marker.ScaleFactor, SpriteEffects.None, 1);
        }

        private static bool IsNativeDrawPath(string AnimationPath)
        {
            if (AnimationPath == "Sorcerer Street/Tombstone Draw Ability")
            {
                return true;
            }
            if (AnimationPath == "Sorcerer Street/Fate Draw Left Ability")
            {
                return true;
            }
            if (AnimationPath == "Sorcerer Street/Fate Draw Right Ability")
            {
                return true;
            }
            return false;
        }

        private static bool IsDisplacementPath(string AnimationPath)
        {
            if (AnimationPath == "Sorcerer Street/Blaster Displacement Left Ability")
            {
                return true;
            }
            if (AnimationPath == "Sorcerer Street/Blaster Displacement Right Ability")
            {
                return true;
            }
            return false;
        }

        private static bool IsDiscardOrRecyclingPath(string AnimationPath)
        {
            if (AnimationPath == "Sorcerer Street/Bulimia Discard Ability")
            {
                return true;
            }
            if (AnimationPath == "Sorcerer Street/Item Recycling Left Ability")
            {
                return true;
            }
            if (AnimationPath == "Sorcerer Street/Item Recycling Right Ability")
            {
                return true;
            }
            return false;
        }
    }
}
