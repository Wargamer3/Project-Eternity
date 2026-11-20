using ProjectEternity.Core.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSpellPresentation : ActionPanelSorcererStreet, IDisposable
    {
        public const double DeathDuration = 29.0 / 60;

        private readonly Player SpellUser;
        private readonly Card CastingCard;
        private readonly TerrainSorcererStreet Target;
        private readonly SpellPresentation Definition;
        private readonly CreatureCard TargetCreature;
        private readonly Player TargetOwner;
        private readonly int PreviousHP;
        private readonly bool PlayerTarget;
        private readonly MapSpellCast SpellCast;
        private ProjectEternity.Core.Rendering.EffectPlayer Visual;
        private AlphaTestEffect VisualEffect;
        private FMODSound Announcement;
        private FMODSound Sound;
        private FMODSound DeathSound;
        private SpellPresentationSequence Sequence;
        private ActionPanelCreatureReturnPresentation[] ArrayDeathPresentation;
        private bool SpellApplied;
        private bool Disposed;
        private bool HitStarted;
        private bool HitFinished;
        private double HitSeconds;
        private double HitDuration;
        private double StageSeconds;

        public Stages Stage;
        public int ResultHP;
        public enum Stages { Casting, HitReaction, Result, Dying, Completed }
        public float CreatureScale
        {
            get
            {
                if (Stage != Stages.Dying)
                {
                    return 1;
                }
                if (StageSeconds >= DeathDuration)
                {
                    return 0;
                }
                return 1 - (float)Math.Floor(StageSeconds * 60) / 30;
            }
        }

        public ActionPanelSpellPresentation(SorcererStreetMap Map, TerrainSorcererStreet Target, SpellPresentation Definition, MapSpellCast SpellCast)
            : this(Map, Target, null, Definition, SpellCast, false)
        {
        }

        public ActionPanelSpellPresentation(SorcererStreetMap Map, Player TargetPlayer, SpellPresentation Definition, MapSpellCast SpellCast)
            : this(Map, null, TargetPlayer, Definition, SpellCast, true)
        {
        }

        private ActionPanelSpellPresentation(SorcererStreetMap Map, TerrainSorcererStreet Target, Player TargetPlayer, SpellPresentation Definition, MapSpellCast SpellCast, bool PlayerTarget)
            : base("Spell Presentation", Map, false)
        {
            SpellUser = SpellCast.SpellUser;
            CastingCard = SpellCast.CardBeingCast;
            this.Target = Target;
            this.Definition = Definition;
            this.PlayerTarget = PlayerTarget;
            if (PlayerTarget)
            {
                TargetOwner = TargetPlayer;
                HitFinished = true;
            }
            else
            {
                if (Target == null || Target.DefendingCreature == null && Definition.HitFrame >= 0)
                {
                    throw new ArgumentException("A creature hit presentation requires a target creature.", nameof(Target));
                }
                TargetCreature = Target.DefendingCreature;
                TargetOwner = Target.PlayerOwner;
                if (TargetOwner == null)
                {
                    TargetOwner = SpellUser;
                }

                if (TargetCreature == null)
                {
                    HitFinished = true;
                }
                else
                {
                    PreviousHP = TargetCreature.CurrentHP;
                }
            }
            ResultHP = PreviousHP;

            this.SpellCast = SpellCast;
        }
        public bool ControlsAnimation(CreatureCard Creature)
        {
            return !Disposed && !TargetDeparts && HitStarted && !HitFinished && Creature == TargetCreature;
        }
        private bool TargetDeparts
        {
            get
            {
                return Definition.TargetMotion == SpellPresentation.TargetMotions.Depart;
            }
        }

        public override void OnSelect()
        {
            if (Sequence != null)
            {
                return;
            }
            try
            {
                Visual = Map.GetSpellVisual(Definition);
                VisualEffect = new AlphaTestEffect(GameScreen.GraphicsDevice);
                if (!Visual.IsEffectModel)
                {
                    throw new InvalidOperationException("Spell presentation requires an effect asset.");
                }
                Visual.IsLooping = false;
                Visual.PlayAnimation(Definition.Animation);
                Visual.RestartAnimation();
                Sequence = new SpellPresentationSequence(Visual.AnimationDuration(Definition.Animation), Definition.SoundFrame / Definition.FramesPerSecond);
                if (Definition.HitFrame / Definition.FramesPerSecond > Visual.AnimationDuration(Definition.Animation))
                {
                    throw new InvalidDataException("The target hit frame is beyond the effect animation.");
                }
                if (!string.IsNullOrEmpty(Definition.Announcement))
                {
                    Announcement = new FMODSound(GameScreen.FMODSystem, Definition.Announcement);
                    Announcement.SetLoop(false);
                }

                Sound = new FMODSound(GameScreen.FMODSystem, Definition.Sound);
                Sound.SetLoop(false);
                if (TargetCreature != null && !TargetDeparts)
                {
                    DeathSound = new FMODSound(GameScreen.FMODSystem, CreatureSounds.DeathSoundPath(TargetCreature.Name));
                    DeathSound.SetLoop(false);
                }

                if (Definition.HitFrame < 0)
                {
                    HitFinished = true;
                }
                if (Announcement != null)
                {
                    Announcement.Play();
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Disposed)
            {
                return;
            }
            try
            {
                double Elapsed = gameTime.ElapsedGameTime.TotalSeconds;
                if (Stage == Stages.Casting)
                {
                    Sequence.Update(Elapsed, Announcement != null && Announcement.IsPlaying());
                    if (Sequence.PlaySound)
                    {
                        Sound.Play();
                    }
                    if (Sequence.VisualStarted)
                    {
                        Visual.SetAnimationSeconds(Sequence.Seconds);
                        double HitTime = Definition.HitFrame / Definition.FramesPerSecond;
                        if (!PlayerTarget && Definition.HitFrame >= 0 && Sequence.Seconds >= HitTime)
                        {
                            StartHit();
                            SampleHit(Sequence.Seconds - HitTime);
                        }
                    }
                    if (!Sequence.IsComplete)
                    {
                        return;
                    }
                    Stage = Stages.HitReaction;
                    if (!HitFinished)
                    {
                        return;
                    }
                    ApplySpellAndShowResult();
                    return;
                }
                if (Stage == Stages.HitReaction)
                {
                    SampleHit(HitSeconds + Elapsed);
                    if (HitFinished)
                    {
                        ApplySpellAndShowResult();
                    }

                    return;
                }
                StageSeconds += Elapsed;
                if (Stage == Stages.Result)
                {
                    if ((SpellUser.IsPlayerControlled && ActiveInputManager.InputConfirmPressed()) || (!SpellUser.IsPlayerControlled && StageSeconds >= 1.5))
                    {
                        if (SpellUser.IsPlayerControlled)
                        {
                            SorcererStreetAudio.PlayMenuConfirm(Map);
                        }
                        AcknowledgeResult();
                    }
                    return;
                }
                if (Stage == Stages.Dying && StageSeconds >= DeathDuration)
                {
                    FinalizeDeath();
                    Stage = Stages.Completed;
                }
                if (Stage != Stages.Completed || Sound.IsPlaying() || (DeathSound != null && DeathSound.IsPlaying()))
                {
                    return;
                }
                Dispose();
                Map.Camera3DOverride = null;
                SpellCast.ContinueTurnAfterSpell(ArrayDeathPresentation);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private void StartHit()
        {
            if (HitStarted)
            {
                return;
            }
            HitStarted = true;
            if (TargetDeparts)
            {
                HitDuration = SorcererStreetUnit.DepartureEndFrame / 60.0;
                return;
            }
            TargetCreature.GamePiece.EnsureGltf(Map.Content);
            ProjectEternity.Core.Rendering.Animated3DModel Model = TargetCreature.GamePiece.UnitGltfModel;
            if (Model == null || Model.AnimationNames.Count == 0)
            {
                HitFinished = true;
                return;
            }
            HitDuration = Model.AnimationDuration(Model.AnimationNames[0]);
            Model.IsLooping = false;
            Model.PlayAnimation(Model.AnimationNames[0]);
            Model.RestartAnimation();
        }

        private void SampleHit(double Seconds)
        {
            if (HitFinished)
            {
                return;
            }
            HitSeconds = Math.Min(Seconds, HitDuration);
            if (TargetDeparts)
            {
                HitFinished = HitSeconds >= HitDuration;
                return;
            }
            TargetCreature.GamePiece.UnitGltfModel.SetAnimationSeconds(HitSeconds);
            if (HitSeconds >= HitDuration)
            {
                HitFinished = true;
                SorcererStreetGltf.PlayCreatureIdle(TargetCreature.GamePiece.UnitGltfModel);
            }
        }

        private void ApplySpellAndShowResult()
        {
            if (SpellApplied)
            {
                return;
            }
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            CreatureCard PreviousDeferred = Context.DeferredDeathCreature;
            Context.DeferredDeathCreature = TargetCreature;
            try
            {
                SpellApplied = SpellCast.PayCostsAndApplyEffects();
            }
            finally
            {
                Context.DeferredDeathCreature = PreviousDeferred;
            }
            if (!SpellApplied)
            {
                Dispose();
                SpellCast.ShowCastFailure();
                return;
            }

            Stage = Stages.Completed;
            if (TargetCreature != null)
            {
                ResultHP = TargetCreature.CurrentHP;
                if (Target.DefendingCreature == TargetCreature && (ResultHP != PreviousHP || ResultHP <= 0))
                {
                    Stage = Stages.Result;
                }
            }
            StageSeconds = 0;
        }

        public void AcknowledgeResult()
        {
            if (Disposed || Stage != Stages.Result)
            {
                throw new InvalidOperationException("There is no spell result to acknowledge.");
            }

            StageSeconds = 0;
            if (ResultHP <= 0)
            {
                Stage = Stages.Dying;
                DeathSound.Play();
            }
            else
            {
                Stage = Stages.Completed;
            }
        }

        public Vector3 GetCreatureScale(CreatureCard Creature)
        {
            if (Creature != TargetCreature)
            {
                return Vector3.One;
            }
            if (TargetDeparts && HitStarted)
            {
                return SorcererStreetUnit.GetDepartureScale(HitSeconds);
            }
            return new Vector3(CreatureScale);
        }

        private void FinalizeDeath()
        {
            if (SpellApplied && TargetCreature != null && TargetCreature.CurrentHP <= 0 && Target.DefendingCreature == TargetCreature)
            {
                SpellActivationContext SpellTargets = new SpellActivationContext(SpellUser, TargetOwner, CastingCard, null,
                    SpellActivationContext.CardLocations.Hand, Target) { SpellType = SpellCast.CastingSpellType };
                HashSet<ActionPanel> ExistingPanels = new HashSet<ActionPanel>(Map.ListActionMenuChoice.GetActionPanels());
                ActionPanelBattleDefenderDefeatedPhase.KillCreature(Map, Target, SpellTargets);

                List<ActionPanelCreatureReturnPresentation> ListDeathPresentation = new List<ActionPanelCreatureReturnPresentation>();
                foreach (ActionPanel Panel in Map.ListActionMenuChoice.GetActionPanels())
                {
                    if (ExistingPanels.Add(Panel) && Panel is ActionPanelCreatureReturnPresentation ReturnPresentation)
                    {
                        ListDeathPresentation.Add(ReturnPresentation);
                    }
                }
                ArrayDeathPresentation = ListDeathPresentation.ToArray();
                Map.UpdateTotalMagic();
            }
        }

        public void DrawEffect(Matrix View, Matrix Projection)
        {
            if (Disposed || Sequence == null || !Sequence.VisualStarted || Sequence.IsComplete)
            {
                return;
            }
            GraphicsDevice Device = GameScreen.GraphicsDevice;
            BlendState Blend = Device.BlendState;
            DepthStencilState Depth = Device.DepthStencilState;
            RasterizerState Rasterizer = Device.RasterizerState;
            SamplerState Sampler = Device.SamplerStates[0];
            try
            {
                Matrix World;
                if (PlayerTarget || TargetCreature == null)
                {
                    Vector3 Position;
                    if (PlayerTarget)
                    {
                        Position = TargetOwner.GamePiece.Position;
                    }
                    else
                    {
                        Position = Target.WorldPosition;
                    }
                    World = Matrix.CreateScale(Definition.Scale) * Matrix.CreateTranslation(Position.X, Position.Z, Position.Y);
                }
                else
                {
                    World = Map3DDrawable.GetCreatureWorld(Map, TargetCreature, Definition.Scale);
                }
                Visual.Draw(Device, new GameTime(), VisualEffect, View, Projection, Matrix.CreateScale(1, 1, -1) * World);
            }
            finally
            {
                Device.BlendState = Blend;
                Device.DepthStencilState = Depth;
                Device.RasterizerState = Rasterizer;
                Device.SamplerStates[0] = Sampler;
            }
        }

        public void Dispose()
        {
            if (Disposed)
            {
                return;
            }
            Disposed = true;
            try
            {
                if (!TargetDeparts && HitStarted && !HitFinished)
                {
                    SorcererStreetGltf.PlayCreatureIdle(TargetCreature.GamePiece.UnitGltfModel);
                }
                FinalizeDeath();
            }
            finally
            {
                Map.Camera3DOverride = null;
                if (VisualEffect != null)
                {
                    VisualEffect.Dispose();
                }
                if (Announcement != null)
                {
                    Announcement.Stop();
                }
                if (Sound != null)
                {
                    Sound.Stop();
                }
                if (DeathSound != null)
                {
                    DeathSound.Stop();
                }
                SoundSystem.ReleaseSound(Announcement);
                SoundSystem.ReleaseSound(Sound);
                SoundSystem.ReleaseSound(DeathSound);
            }
        }

        protected override void OnCancelPanel()
        {
            Dispose();
            Map.Camera3DOverride = null;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Stage != Stages.Result || Disposed)
            {
                return;
            }
            float Ratio = Constants.Height / 720f;
            int X = Constants.Width / 2;
            float LineHeight = Math.Max(Map.fntMenuText.LineSpacing + 4, 36 * Ratio);
            int Y = Constants.Height - (int)(2 * LineHeight + Math.Max(110, 110 * Ratio));
            string HPText = "HP " + PreviousHP + " -> " + ResultHP;
            g.DrawStringMiddleAligned(Map.fntMenuText, TargetOwner.Name + "'s", new Vector2(X, Y), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, TargetCreature.Name, new Vector2(X, Y + LineHeight), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, HPText, new Vector2(X, Y + 2 * LineHeight), Color.White);
            if (SpellUser.IsPlayerControlled)
            {
                MenuHelper.DrawFingerIcon(g, new Vector2(X + Map.fntMenuText.MeasureString(HPText).X / 2 + 18 * Ratio, Y + 2 * LineHeight));
            }
        }
        public override void DoRead(ByteReader BR)
        {
            throw new NotSupportedException("Spell presentation is local-only.");
        }

        public override void DoWrite(ByteWriter BW)
        {
            throw new NotSupportedException("Spell presentation is local-only.");
        }

        protected override ActionPanel Copy()
        {
            throw new NotSupportedException("Spell presentation is local-only.");
        }

    }
}
