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

        private readonly SorcererStreetBattleContext Battle;
        private readonly BattleDrawMessage DrawMessage;
        private readonly Queue<BattleAbilityAnimation> PendingAbilityAnimations;
        private readonly List<FMODSound> ListCompletingAbilitySound;
        private BattleCardAnimation AbilityAnimation;
        private FMODSound FinalDeathSound;

        public BattleCreatureInfo AnimationCreature
        {
            get
            {
                if (AbilityAnimation == null)
                {
                    return null;
                }
                return AbilityAnimation.Screen.AnimatedCreature;
            }
        }

        public int PendingAnimationCount => PendingAbilityAnimations.Count;

        public BattleAbilityPlayback(SorcererStreetBattleContext Battle, BattleDrawMessage DrawMessage)
        {
            this.Battle = Battle;
            this.DrawMessage = DrawMessage;
            PendingAbilityAnimations = new Queue<BattleAbilityAnimation>();
            ListCompletingAbilitySound = new List<FMODSound>();
        }

        public void QueueAnimation(BattleAbilityAnimation Animation)
        {
            PendingAbilityAnimations.Enqueue(Animation);
        }

        public void QueueBattleAnimation(BattleCreatureInfo AnimatedCreature, string AnimationPath, Card DisplayedCard = null, BattleCreatureInfo Recipient = null)
        {
            QueueBattleAnimation(AnimatedCreature, AnimationPath, DisplayedCard, Recipient, -1);
        }

        public void QueueBattleAnimation(BattleCreatureInfo AnimatedCreature, string AnimationPath, Card DisplayedCard, BattleCreatureInfo Recipient, int CardArtworkChangeFrame)
        {
            QueueAnimation(new BattleAbilityAnimation(AnimatedCreature, AnimationPath, DisplayedCard, Recipient, false, CardArtworkChangeFrame));
        }

        // Queues an animation file that was already chosen for the animated creature's side, so playback never mirrors it.
        public void QueueSideOrientedAnimation(BattleCreatureInfo AnimatedCreature, string AnimationPath, Card DisplayedCard)
        {
            QueueAnimation(new BattleAbilityAnimation(AnimatedCreature, AnimationPath, DisplayedCard, null, false, -1, true));
        }

        public void QueueBattleMessage(BattleCreatureInfo MessageCreature, string Message)
        {
            QueueAnimation(new BattleAbilityAnimation(Message, MessageCreature));
        }

        // Removes the queued animations that have not started and returns them in their order.
        public List<BattleAbilityAnimation> TakeQueuedAnimations()
        {
            List<BattleAbilityAnimation> ListQueuedAnimation = new List<BattleAbilityAnimation>(PendingAbilityAnimations);
            PendingAbilityAnimations.Clear();
            return ListQueuedAnimation;
        }

        public void ClearAnimations()
        {
            DrawMessage.Dispose();
            if (AbilityAnimation != null)
            {
                AbilityAnimation.ActiveAnimation.Unload();
                AbilityAnimation = null;
            }
            PendingAbilityAnimations.Clear();
            if (FinalDeathSound != null)
            {
                FinalDeathSound.Stop();
                SoundSystem.ReleaseSound(FinalDeathSound);
                FinalDeathSound = null;
            }
            foreach (FMODSound AbilitySound in ListCompletingAbilitySound)
            {
                AbilitySound.Stop();
                SoundSystem.ReleaseSound(AbilitySound);
            }
            ListCompletingAbilitySound.Clear();
        }

        public void UpdateCompletingAbilitySounds()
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

        public void BeginDrawAnimation(CustomSpriteBatch Graphics)
        {
            if (AbilityAnimation != null)
            {
                AbilityAnimation.BeginDraw(Graphics);
            }
        }

        public void DrawAnimation(CustomSpriteBatch Graphics)
        {
            if (AbilityAnimation != null)
            {
                AbilityAnimation.Draw(Graphics);
            }
        }

        // Plays the queued animations one at a time. Returns true while one is playing or was just started.
        public bool UpdateQueuedAnimation(GameTime Frame, ContentManager Content)
        {
            // Without content, as on the server, nothing is drawn: the queued animations are dropped.
            if (Content == null)
            {
                ClearAnimations();
                return false;
            }

            if (AbilityAnimation != null)
            {
                AbilityAnimation.Update(Frame);
                foreach (string ReachedEvent in AbilityAnimation.Screen.ListReachedEvent)
                {
                    if (ReachedEvent == AnimationScreen.CardDrawnEvent)
                    {
                        DrawMessage.Show(AbilityAnimation.Screen.AnimatedCreature == Battle.DefenderCreature);
                    }
                }

                AbilityAnimation.Screen.ListReachedEvent.Clear();
                if (AbilityAnimation.HasEnded)
                {
                    ListCompletingAbilitySound.AddRange(AbilityAnimation.Screen.DetachFullLengthSounds());
                    AbilityAnimation.ActiveAnimation.Unload();
                    AbilityAnimation = null;
                }
                return true;
            }

            if (FinalDeathSound != null)
            {
                if (FinalDeathSound.IsPlaying())
                {
                    return true;
                }

                SoundSystem.ReleaseSound(FinalDeathSound);
                FinalDeathSound = null;
            }

            if (PendingAbilityAnimations.Count == 0)
            {
                return false;
            }

            BattleAbilityAnimation Pending = PendingAbilityAnimations.Peek();
            if (Pending.CardDeath && Pending.AttackAnimationPath == BattleCardDeathAnimation.VoiceOnlyAnimationPath)
            {
                Pending.Creature.HideBattleCard = true;
                FinalDeathSound = PlayDeathSound(Pending.Creature.Creature);
                PendingAbilityAnimations.Dequeue();
                return true;
            }

            bool OnRight = Pending.Creature == Battle.DefenderCreature;
            if (Pending.Message != null)
            {
                DrawMessage.Show(Pending.Message, OnRight);
                PendingAbilityAnimations.Dequeue();
                return true;
            }

            BattleCardAnimation LoadedAbilityAnimation = new BattleCardAnimation(Pending.AttackAnimationPath, Pending.Creature, OnRight, false, Pending.OrientedForSide, Content);
            LoadedAbilityAnimation.SetDisplayedItem(Pending.DisplayedCard, Pending.Recipient);
            LoadedAbilityAnimation.LoadOnBattleCard();
            AbilityAnimation = LoadedAbilityAnimation;
            PendingAbilityAnimations.Dequeue();

            AbilityAnimation.Screen.SetCardArtworkChangeFrame(Pending.CardArtworkChangeFrame);
            if (Pending.CardDeath)
            {
                Pending.Creature.HideBattleCard = true;
                FMODSound DeathSound = PlayDeathSound(Pending.Creature.Creature);
                if (DeathSound != null)
                {
                    ListCompletingAbilitySound.Add(DeathSound);
                }
            }
            else if (Pending.DisplacementMessage != null && Pending.Creature.DisplacedFromBattle)
            {
                DrawMessage.Show(Pending.DisplacementMessage, OnRight);
            }
            return true;
        }

        private static FMODSound PlayDeathSound(CreatureCard DefeatedCreature)
        {
            if (GameScreen.FMODSystem == null)
            {
                return null;
            }

            string DeathSoundPath = DefeatedCreature.GetDeathSoundPath();
            if (DeathSoundPath == null)
            {
                return null;
            }

            FMODSound DeathSound = new FMODSound(GameScreen.FMODSystem, DeathSoundPath);
            DeathSound.SetLoop(false);
            DeathSound.Play();
            return DeathSound;
        }
    }
}
