using System;
using System.Collections.Generic;
using FMOD;
using ProjectEternity.GameScreens.AnimationScreen;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleAbilityPlayback
    {
        private const double AbilityIntroSeconds = 2.5;
        private const float ItemCardScale = 0.4f;
        private const float CreatureCardScale = 1f;

        private readonly SorcererStreetBattleContext Battle;
        private readonly BattleAbilitySequence Sequence;
        private double AnimationTime;
        private bool ShowingEffect;

        private readonly Queue<BattleAbilityAnimation> PendingAbilityAnimations;
        private readonly List<FMODSound> ListCompletingAbilitySound;
        private SimpleAnimation AbilityAnimation;
        private AnimationScreen AbilityScreen;

        public BattleDrawMessage DrawMessage { get; }

        internal BattleCreatureInfo AnimationCreature
        {
            get
            {
                if (AbilityScreen == null)
                {
                    return null;
                }
                return AbilityScreen.Defender;
            }
        }

        internal int PendingAnimationCount => PendingAbilityAnimations.Count;

        internal BattleAbilityPlayback(SorcererStreetBattleContext Battle, BattleAbilitySequence Sequence)
        {
            this.Battle = Battle;
            this.Sequence = Sequence;
            PendingAbilityAnimations = new Queue<BattleAbilityAnimation>();
            ListCompletingAbilitySound = new List<FMODSound>();
            DrawMessage = new BattleDrawMessage();
        }

        internal void QueueAnimation(BattleAbilityAnimation Animation)
        {
            PendingAbilityAnimations.Enqueue(Animation);
        }

        internal void ClearAnimations()
        {
            DrawMessage.Dispose();
            if (AbilityAnimation != null)
            {
                AbilityAnimation.ActiveAnimation.Unload();
                AbilityAnimation = null;
                AbilityScreen = null;
            }
            PendingAbilityAnimations.Clear();
            foreach (FMODSound Sound in ListCompletingAbilitySound)
            {
                Sound.Stop();
                SoundSystem.ReleaseSound(Sound);
            }
            ListCompletingAbilitySound.Clear();
        }

        internal void UpdateCompletingAbilitySounds()
        {
            for (int S = ListCompletingAbilitySound.Count - 1; S >= 0; S--)
            {
                FMODSound Sound = ListCompletingAbilitySound[S];
                if (!Sound.IsPlaying())
                {
                    SoundSystem.ReleaseSound(Sound);
                    ListCompletingAbilitySound.RemoveAt(S);
                }
            }
        }

        internal void BeginDrawAnimation(CustomSpriteBatch Graphics)
        {
            if (AbilityAnimation != null)
            {
                AbilityAnimation.BeginDraw(Graphics);
            }
        }

        internal void DrawAnimation(CustomSpriteBatch Graphics)
        {
            if (AbilityAnimation != null)
            {
                AbilityAnimation.Draw(Graphics);
            }
        }

        internal void Reset()
        {
            AnimationTime = 0;
            ShowingEffect = false;
        }

        public bool StartAbilities(string Requirement)
        {
            Reset();
            return Sequence.StartAbilities(Requirement);
        }

        public bool Update(GameTime Frame, ContentManager Content = null)
        {
            UpdateCompletingAbilitySounds();
            if (Content == null)
            {
                ClearAnimations();
            }
            else if (UpdateQueuedAnimation(Frame, Content))
            {
                return true;
            }

            if (!Sequence.HasPendingAbility)
            {
                Sequence.FinishPhase();
                return false;
            }

            AnimationTime += Frame.ElapsedGameTime.TotalSeconds;
            if (!ShowingEffect)
            {
                if (AnimationTime > AbilityIntroSeconds)
                {
                    Sequence.ApplyCurrentAbility();
                    ShowingEffect = true;
                }
            }
            else if (AnimationTime > AbilityIntroSeconds + Battle.ListActivatedEffect.Count)
            {
                Sequence.AdvanceToNextAbility();
                Reset();
                if (!Sequence.HasPendingAbility)
                {
                    Sequence.FinishPhase();
                }
            }
            return Sequence.HasPendingAbility;
        }

        private bool UpdateQueuedAnimation(GameTime Frame, ContentManager Content)
        {
            if (AbilityAnimation != null)
            {
                AbilityAnimation.Update(Frame);
                if (AbilityAnimation.HasEnded)
                {
                    if (AbilityScreen.IsNativeCardPresentation && !AbilityScreen.IsNativeDrawPresentation)
                    {
                        ListCompletingAbilitySound.AddRange(AbilityScreen.DetachFullLengthSounds());
                    }
                    AbilityAnimation.ActiveAnimation.Unload();
                    AbilityAnimation = null;
                    AbilityScreen = null;
                }
                return true;
            }

            if (PendingAbilityAnimations.Count == 0)
            {
                return false;
            }

            BattleAbilityAnimation Pending = PendingAbilityAnimations.Peek();
            bool OnRight = Pending.Creature == Battle.DefenderCreature;

            AbilityAnimation = ActionPanelBattleAttackAnimationPhase.InitAnimation(OnRight, Pending.AttackAnimationPath, Pending.Creature, true, false, Content, Pending.DisplayedCard, Pending.Recipient, false, out AbilityScreen);

            AbilityScreen.DrawSceneCard = false;
            if (AbilityScreen.IsDisplacementPresentation)
            {
                DrawMessage.Show("Blown away", OnRight);
            }
            else if (Pending.AttackAnimationPath == "Sorcerer Street/Fate Draw Left Ability" || Pending.AttackAnimationPath == "Sorcerer Street/Fate Draw Right Ability")
            {
                AbilityScreen.DelayedDrawMessage = () => DrawMessage.Show(OnRight);
            }
            PendingAbilityAnimations.Dequeue();
            return true;
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font)
        {
            if (!Sequence.HasPendingAbility)
            {
                return;
            }

            if (AnimationTime < 0.9)
            {
                DrawActivatingCard(g, GetCardPulse());
                return;
            }

            if (AnimationTime < 1.5)
            {
                return;
            }

            string Message = "Ability Values Changed";
            if (AnimationTime > AbilityIntroSeconds)
            {
                int EffectIndex = (int)Math.Ceiling(AnimationTime - (AbilityIntroSeconds + 1));
                if (EffectIndex >= Battle.ListActivatedEffect.Count)
                {
                    return;
                }
                Message = Battle.ListActivatedEffect[EffectIndex].ActivationInfo;
            }

            if (Sequence.CurrentAbility.ActivatedByItem)
            {
                DrawActivatingCard(g, 0);
            }
            DrawAbilityText(g, Font, Message);
        }

        private float GetCardPulse()
        {
            if (AnimationTime < 0.3)
            {
                return (float)Math.Sin((AnimationTime / 0.6) * MathHelper.Pi) * 0.07f;
            }
            if (AnimationTime < 0.6)
            {
                return 0.07f;
            }
            return (float)Math.Sin(((AnimationTime - 0.3) / 0.6) * MathHelper.Pi) * 0.07f;
        }

        private void DrawActivatingCard(CustomSpriteBatch g, float Pulse)
        {
            if (Sequence.CurrentAbility.ActivatedByItem)
            {
                Texture2D ItemSprite = Sequence.CurrentAbility.SkillSourceItem.sprCard;
                float X = Constants.Width / 8;
                if (!Sequence.IsInvaderTurn)
                {
                    X = Constants.Width - Constants.Width / 8;
                }

                float Y = Constants.Height / 16 + (ItemSprite.Height / 2) * ItemCardScale;
                float Scale = ItemCardScale + Pulse;
                Card.DrawCardMiniatureCentered(g, ItemSprite, MenuHelper.sprCardBack, Color.White, X, Y, -Scale, Scale, false);
                return;
            }

            Texture2D CreatureSprite = Battle.InvaderCreature.Creature.sprCard;
            float CreatureX = Constants.Width / 9 + CreatureSprite.Width / 2;
            if (!Sequence.IsInvaderTurn)
            {
                CreatureSprite = Battle.DefenderCreature.Creature.sprCard;
                CreatureX = Constants.Width - Constants.Width / 9 - CreatureSprite.Width / 2;
            }

            float CreatureY = Constants.Height / 12 * CreatureCardScale;
            float CreatureScale = CreatureCardScale + Pulse;
            Card.DrawCardMiniature(g, CreatureSprite, MenuHelper.sprCardBack, Color.White, CreatureX, CreatureY, -CreatureScale, CreatureScale, false);
        }

        private void DrawAbilityText(CustomSpriteBatch g, SpriteFont Font, string Message)
        {
            int TextX = Constants.Width / 12;
            if (!Sequence.IsInvaderTurn)
            {
                TextX = Constants.Width - Constants.Width / 3 - Constants.Width / 12;
            }

            float TextY = Constants.Height / 1.8f;
            int BoxWidth = Constants.Width / 3;
            MenuHelper.DrawBorderlessBox(g, new Vector2(TextX, (int)TextY), BoxWidth, Constants.Height / 14);

            Vector2 TextCenter = new Vector2(TextX + Constants.Width / 6, TextY + Constants.Height / 28);
            Vector2 TextSize = Font.MeasureString(Message);
            int AvailableTextWidth = BoxWidth - 12;
            if (TextSize.X <= AvailableTextWidth)
            {
                g.DrawStringCentered(Font, Message, TextCenter, Color.White);
                return;
            }

            g.DrawString(Font, Message, TextCenter, Color.White, 0, TextSize / 2, AvailableTextWidth / TextSize.X, SpriteEffects.None, 0);
        }
    }
}
