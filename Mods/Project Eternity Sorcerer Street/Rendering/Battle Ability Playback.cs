using System;
using System.Collections.Generic;
using ProjectEternity.Core.Graphics;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleAbilityPlayback
    {

        private readonly SorcererStreetBattleContext Battle;
        private readonly BattleDrawMessage DrawMessage;
        private readonly Queue<BattleAbilityAnimation> PendingAbilityAnimations;
        private readonly List<FMODSound> ListCompletingAbilitySound;
        private CreatureCardAnimation PlayingAnimation;
        private FMODSound FinalDeathSound;

        public BattleCreatureInfo PlayingAnimationCreature
        {
            get
            {
                if (PlayingAnimation == null)
                {
                    return null;
                }
                return PlayingAnimation.Animation.AnimatedCreature;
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

        public bool IsOnRight(BattleCreatureInfo Creature)
        {
            return Creature == Battle.DefenderCreature;
        }

        public BattleCreatureInfo GetOpponent(BattleCreatureInfo Creature)
        {
            if (IsOnRight(Creature))
            {
                return Battle.InvaderCreature;
            }

            return Battle.DefenderCreature;
        }

        public void ShowMessage(BattleCreatureInfo MessageCreature, string Message)
        {
            DrawMessage.Show(Message, IsOnRight(MessageCreature));
        }

        public void PlayCardAnimation(CreatureCardAnimation CardAnimation)
        {
            CardAnimation.LoadOnBattleCard();
            PlayingAnimation = CardAnimation;
        }

        public void KeepSoundPlaying(FMODSound Sound)
        {
            ListCompletingAbilitySound.Add(Sound);
        }

        public void WaitForDeathSound(FMODSound DeathSound)
        {
            FinalDeathSound = DeathSound;
        }

        public List<BattleAbilityAnimation> TakeQueuedAnimations()
        {
            List<BattleAbilityAnimation> ListQueuedAnimation = new List<BattleAbilityAnimation>(PendingAbilityAnimations);
            PendingAbilityAnimations.Clear();
            return ListQueuedAnimation;
        }

        public void ClearAnimations()
        {
            DrawMessage.Dispose();
            if (PlayingAnimation != null)
            {
                PlayingAnimation.ActiveAnimation.Unload();
                PlayingAnimation = null;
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

        public void BeginDrawAnimation(CustomSpriteBatch g)
        {
            if (PlayingAnimation != null)
            {
                PlayingAnimation.BeginDraw(g);
            }
        }

        public void DrawAnimation(CustomSpriteBatch g)
        {
            if (PlayingAnimation != null)
            {
                PlayingAnimation.Draw(g);
            }
        }

        public bool UpdateQueuedAnimation(GameTime gameTime, ContentManager Content)
        {
            if (Content == null)
            {
                ClearAnimations();
                return false;
            }

            if (PlayingAnimation != null)
            {
                PlayingAnimation.Update(gameTime);
                if (PlayingAnimation.HasEnded)
                {
                    ListCompletingAbilitySound.AddRange(PlayingAnimation.Animation.DetachFullLengthSounds());
                    PlayingAnimation.ActiveAnimation.Unload();
                    PlayingAnimation = null;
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

            BattleAbilityAnimation NextAnimation = PendingAbilityAnimations.Dequeue();
            NextAnimation.Start(this, Content);
            return true;
        }
    }
}
