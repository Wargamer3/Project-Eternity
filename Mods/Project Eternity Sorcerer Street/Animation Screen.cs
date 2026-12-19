using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class AnimationScreen : AnimationLooped
    {
        private const string BattleCardLeavesEvent = "Battle Card Leaves";
        public bool HorizontalMirror;
        public BattleCreatureInfo AnimatedCreature;
        public int OriginalHP;
        public bool PlaysOnce;
        private int CardArtworkChangeFrame = -1;
        public PresentedCard PresentedCard;
        public CardBook DisplayedBook;

        private readonly BattleAnimationLayers Layers;
        private BookCoverBinding BookCoverBinding;

        public AnimationScreen(string AnimationPath, BattleCreatureInfo AnimatedCreature, bool HorizontalMirror)
            : base(AnimationPath)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            IsOnTop = false;


            this.AnimatedCreature = AnimatedCreature;
            this.HorizontalMirror = HorizontalMirror;

            OriginalHP = AnimatedCreature.FinalHP;
            Layers = new BattleAnimationLayers(this);
        }

        public override void Load()
        {
            LoadCoreTimelines();
            base.Load();

            InitRessources();
            AssignCreatureCardToMarkers();
            CreateLayerTargets();

            if (PresentedCard != null)
            {
                PresentedCard.BindToAnimation(this);
            }
        }

        public void SetCardArtworkChangeFrame(int Frame)
        {
            CardArtworkChangeFrame = Frame;
            if (Frame == 0)
            {
                AnimatedCreature.Animation.StaticSprite = AnimatedCreature.Creature.sprCard;
            }
        }

        public override void Update(GameTime gameTime)
        {
            if (!PlaysOnce)
            {
                base.Update(gameTime);
                return;
            }
            if (HasLooped)
            {
                return;
            }
            if (ActiveKeyFrame == CardArtworkChangeFrame)
            {
                AnimatedCreature.Animation.StaticSprite = AnimatedCreature.Creature.sprCard;
            }

            UpdateKeyFrame(ActiveKeyFrame++);
            int End = LoopEnd;
            for (int L = 0; L < ListAnimationLayer.BasicLayerCount; L++)
            {
                End = Math.Max(End, GetLayerEndFrame(ListAnimationLayer[L]));
            }
            if (ActiveKeyFrame > End)
            {
                HasLooped = true;
            }
        }

        public override void OnEventTimelineSpawn(AnimationLayer ActiveLayer, EventTimeline ActiveEvent)
        {
            if (ActiveEvent.EventName == BattleCardLeavesEvent)
            {
                AnimatedCreature.HideBattleCard = true;
            }
        }

        public List<FMODSound> DetachFullLengthSounds()
        {
            List<FMODSound> ListDetachedSound = new List<FMODSound>();
            for (int S = 0; S < ListActiveSFX.Count; S++)
            {
                SFX ActiveSFX = ListActiveSFX[S];
                if (ActiveSFX.Length >= 0 || ActiveSFX.Loop)
                {
                    continue;
                }

                if (ActiveSFX.SFXSound != null)
                {
                    ListDetachedSound.Add(ActiveSFX.SFXSound);
                    ActiveSFX.SFXSound = null;
                }

                ListActiveSFX.RemoveAt(S--);
            }

            return ListDetachedSound;
        }

        public override void Unload()
        {
            base.Unload();
            BookCoverBinding = null;

            HashSet<FMODSound> SetSoundToRelease = new HashSet<FMODSound>();
            for (int S = 0; S < ListActiveSFX.Count; S++)
            {
                if (ListActiveSFX[S].SFXSound != null)
                {
                    SetSoundToRelease.Add(ListActiveSFX[S].SFXSound);
                }
            }
            if (ListAnimationLayer != null)
            {
                for (int L = 0; L < ListAnimationLayer.Count; L++)
                {
                    ReleaseLayerSounds(ListAnimationLayer[L], SetSoundToRelease);
                }
            }
            foreach (FMODSound SoundToRelease in SetSoundToRelease)
            {
                SoundToRelease.Stop();
                SoundSystem.ReleaseSound(SoundToRelease);
            }
            ListActiveSFX.Clear();

            if (PresentedCard != null)
            {
                PresentedCard.Unload();
            }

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
            Layers.BeginDraw(g);
        }

        public void DrawEffectLayer(CustomSpriteBatch g, AnimationLayer Layer)
        {
            DrawRuntimeLayer(g, Layer, false, false, null, true, ActiveKeyFrame - 1);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Layers.Draw(g);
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

            foreach (KeyValuePair<string, Timeline> TimelineEntry in LoadTimelines("Sorcerer Street", this, Content))
            {
                DicTimeline[TimelineEntry.Key] = TimelineEntry.Value;
            }

            DicTimeline["Damage"] = new SorcererStreetDamageTimeline(this, Content);
        }

        public BookCoverBinding LoadBookCover()
        {
            if (BookCoverBinding == null)
            {
                BookCoverBinding = new BookCoverBinding(Content, DisplayedBook);
            }

            return BookCoverBinding;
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
                        if (Marker.MarkerType != PresentedCard.PresentedCardMarkerType)
                        {
                            Marker.Sprite = AnimatedCreature.Creature.sprCard;
                        }
                    }
                }
            }
        }

        private void CreateLayerTargets()
        {
            for (int L = ListAnimationLayer.Count - 1; L >= 0; --L)
            {
                ListAnimationLayer[L].renderTarget = new RenderTarget2D(GraphicsDevice, GraphicsDevice.PresentationParameters.BackBufferWidth,
                    GraphicsDevice.PresentationParameters.BackBufferHeight, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, 0, RenderTargetUsage.PreserveContents);
            }
        }

        private static int GetLayerEndFrame(AnimationLayer Layer)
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
                    VisibleTimeline ActiveVisibleTimeline = (VisibleTimeline)ListTimeline[T];
                    if (!Found || ActiveVisibleTimeline.DeathFrame > End)
                    {
                        End = ActiveVisibleTimeline.DeathFrame;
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
                End = Math.Max(End, GetLayerEndFrame(Layer.ListChildren[C]));
            }
            return End;
        }

        private static void ReleaseLayerSounds(AnimationLayer Layer, HashSet<FMODSound> SetSoundToRelease)
        {
            foreach (List<Timeline> ListTimeline in Layer.DicTimelineEvent.Values)
            {
                for (int T = 0; T < ListTimeline.Count; T++)
                {
                    if (!(ListTimeline[T] is SFXTimeline))
                    {
                        continue;
                    }
                    SFXTimeline SoundTimeline = (SFXTimeline)ListTimeline[T];
                    foreach (AnimationObjectKeyFrame Frame in SoundTimeline.DicAnimationKeyFrame.Values)
                    {
                        SFXTimeline.SFXKeyFrame Key = (SFXTimeline.SFXKeyFrame)Frame;
                        if (Key.SFX.SFXSound != null)
                        {
                            SetSoundToRelease.Add(Key.SFX.SFXSound);
                        }
                        Key.SFX.SFXSound = null;
                    }
                }
            }
            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                ReleaseLayerSounds(Layer.ListChildren[C], SetSoundToRelease);
            }
        }

        public void MatchLayerTarget(AnimationLayer Layer, Viewport Viewport, bool ReplaceDisposedTarget)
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
            Layer.renderTarget = new RenderTarget2D(GraphicsDevice, Viewport.Width, Viewport.Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, 0, RenderTargetUsage.PreserveContents);
        }
    }
}
