using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleAbilitySequence
    {
        public const double AbilityIntroSeconds = 2.5;
        private readonly SorcererStreetBattleContext Battle;
        private string Requirement;
        private List<SkillActivationContext> ListPendingAbility;
        private BattleCreatureInfo AbilityOwner;
        private BattleCreatureInfo AbilityOpponent;
        public bool IsInvaderTurn;
        public double CurrentAbilitySeconds;
        private bool CurrentAbilityApplied;
        private Card AnnouncedItem;
        private List<BattleAbilityAnimation> ListIntroHeldAnimation;

        public bool HasPendingAbility
        {
            get
            {
                return ListPendingAbility.Count > 0;
            }
        }
        public bool HoldsBars
        {
            get
            {
                return HasPendingAbility && CurrentAbilityApplied && CurrentAbilitySeconds <= AbilityIntroSeconds;
            }
        }
        public SkillActivationContext CurrentAbility
        {
            get
            {
                return ListPendingAbility[0];
            }
        }
        public string CurrentAbilityDescription
        {
            get
            {
                foreach (BaseAutomaticSkill ActiveSkill in CurrentAbility.DicSkillActivation.Keys)
                {
                    if (!string.IsNullOrEmpty(ActiveSkill.Description))
                    {
                        return ActiveSkill.Description;
                    }
                }

                return string.Empty;
            }
        }

        public BattleAbilitySequence(SorcererStreetBattleContext Battle)
        {
            this.Battle = Battle;
            ListPendingAbility = new List<SkillActivationContext>();
            ListIntroHeldAnimation = new List<BattleAbilityAnimation>();
        }

        public void Reset()
        {
            ListPendingAbility.Clear();
            ListIntroHeldAnimation.Clear();
            AnnouncedItem = null;
            RestartAbilityClock();
        }

        private void RestartAbilityClock()
        {
            CurrentAbilitySeconds = 0;
            CurrentAbilityApplied = false;
        }

        public bool StartAbilities(string Requirement)
        {
            return StartCollectedAbilities(Requirement, Battle.SkillActivation.GetAvailableActivation(Requirement));
        }

        public bool StartCollectedAbilities(string Requirement, List<SkillActivationContext> ListCollectedAbility)
        {
            Reset();
            this.Requirement = Requirement;
            AbilityOwner = Battle.SelfCreature;
            AbilityOpponent = Battle.OpponentCreature;
            IsInvaderTurn = Battle.SelfCreature == Battle.InvaderCreature;
            AddSeparateAbilities(ListCollectedAbility, false);

            return ListPendingAbility.Count > 0;
        }

        private void AddSeparateAbilities(List<SkillActivationContext> ListCollectedAbility, bool ItemAbilitiesOnly)
        {
            foreach (SkillActivationContext CollectedAbility in ListCollectedAbility)
            {
                if (ItemAbilitiesOnly && !CollectedAbility.ActivatedByItem)
                {
                    continue;
                }

                foreach (KeyValuePair<BaseAutomaticSkill, List<BaseSkillActivation>> SkillWithActivations in CollectedAbility.DicSkillActivation)
                {
                    Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSingleSkillActivation = new Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>>();
                    DicSingleSkillActivation.Add(SkillWithActivations.Key, SkillWithActivations.Value);
                    ListPendingAbility.Add(new SkillActivationContext(CollectedAbility.SkillSourceItem, DicSingleSkillActivation, CollectedAbility.SkillSourceCreature,
                        CollectedAbility.CreatureEnchant, CollectedAbility.PlayerEnchant, CollectedAbility.RequirementName));
                }
            }
        }

        public bool Update(GameTime gameTime, ContentManager Content = null)
        {
            Battle.AbilityPlayback.UpdateCompletingAbilitySounds();
            if (Battle.AbilityPlayback.UpdateQueuedAnimation(gameTime, Content))
            {
                return true;
            }

            if (!HasPendingAbility)
            {
                FinishPhase();
                return false;
            }

            if (!CurrentAbilityApplied)
            {
                ApplyCurrentAbility();
                CurrentAbilityApplied = true;
                if (Battle.ListActivatedEffect.Count == 0)
                {
                    AdvanceToNextAbility();
                    RestartAbilityClock();
                    if (!HasPendingAbility)
                    {
                        FinishPhase();
                    }

                    return HasPendingAbility;
                }

                ListIntroHeldAnimation.AddRange(Battle.AbilityPlayback.TakeQueuedAnimations());
                if (CurrentAbility.ActivatedByItem && CurrentAbility.SkillSourceItem != AnnouncedItem)
                {
                    AnnouncedItem = CurrentAbility.SkillSourceItem;
                    BattleItemActivationAnimation.QueueItemActivation(Battle, AbilityOwner, AnnouncedItem);
                }

                return true;
            }

            if (CurrentAbilitySeconds <= AbilityIntroSeconds)
            {
                CurrentAbilitySeconds += gameTime.ElapsedGameTime.TotalSeconds;
                if (CurrentAbilitySeconds > AbilityIntroSeconds)
                {
                    foreach (BattleAbilityAnimation HeldAnimation in ListIntroHeldAnimation)
                    {
                        Battle.AbilityPlayback.QueueAnimation(HeldAnimation);
                    }

                    ListIntroHeldAnimation.Clear();
                }

                return true;
            }

            CurrentAbilitySeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (CurrentAbilitySeconds > AbilityIntroSeconds + Battle.ListActivatedEffect.Count)
            {
                AdvanceToNextAbility();
                RestartAbilityClock();
                if (!HasPendingAbility)
                {
                    FinishPhase();
                }
            }

            return HasPendingAbility;
        }

        public void ApplyCurrentAbility()
        {
            Battle.SetBattleAbilityOwner(AbilityOwner, AbilityOpponent);
            Battle.ListActivatedEffect.Clear();
            Battle.SkillActivation.ActivateSkill(CurrentAbility);
        }

        public void AdvanceToNextAbility()
        {
            bool CreatureAbilityApplied = !CurrentAbility.ActivatedByItem;
            ListPendingAbility.RemoveAt(0);
            if (CreatureAbilityApplied && (ListPendingAbility.Count == 0 || ListPendingAbility[0].ActivatedByItem))
            {
                RefreshItemAbilities();
            }
        }

        public void ApplyPendingAbilities()
        {
            while (HasPendingAbility)
            {
                ApplyCurrentAbility();
                AdvanceToNextAbility();
            }
            FinishPhase();
        }

        public void FinishPhase()
        {
            Battle.SetBattleAbilityOwner(Battle.InvaderCreature, Battle.DefenderCreature);
            Battle.ListActivatedEffect.Clear();
        }

        private void RefreshItemAbilities()
        {
            Battle.SetBattleAbilityOwner(AbilityOwner, AbilityOpponent);
            for (int A = ListPendingAbility.Count - 1; A >= 0; A--)
            {
                if (ListPendingAbility[A].ActivatedByItem)
                {
                    ListPendingAbility.RemoveAt(A);
                }
            }
            AddSeparateAbilities(Battle.SkillActivation.GetAvailableActivation(Requirement), true);
        }
    }
}
