using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Executes one ability event for the creature selected in the battle context, one ability at a time, waiting for each ability's animations. Each ability of a card's skill chain is presented on its own.</summary>
    public sealed class BattleAbilitySequence
    {
        // Seconds the activating card and the ability's name are shown before the ability's results.
        public const double AbilityIntroSeconds = 2.5;
        private readonly SorcererStreetBattleContext Battle;
        private string Requirement;
        private List<SkillActivationContext> ListPendingAbility;
        // The creature whose abilities this event plays, and its opponent. The context is aimed back at them before each ability.
        private BattleCreatureInfo AbilityOwner;
        private BattleCreatureInfo AbilityOpponent;
        public bool IsInvaderTurn;
        // Seconds since the current ability started its intro.
        public double CurrentAbilitySeconds;
        private bool CurrentAbilityApplied;
        // The item last announced in this event. An item with several abilities is announced once.
        private Card AnnouncedItem;
        // The animations the current ability queued when it was applied. They play once its intro ends.
        private List<BattleAbilityAnimation> ListIntroHeldAnimation;

        public bool HasPendingAbility
        {
            get
            {
                return ListPendingAbility.Count > 0;
            }
        }
        // The current ability is applied before its intro; the HP and ST bars show its results once the intro ends.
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
        /// <summary>The text its author gave the current ability, shown while it activates. Empty when it has none.</summary>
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

        // For a phase that collects its abilities its own way.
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

        // A card's abilities for one event are collected together. They are queued one by one so each is presented with its own text.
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

        // Returns true while the battle phase must wait for an animation or for the current ability.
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

            // The ability is applied first, then announced. An ability that shows no text is not presented.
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
            // Each activated effect's text stays on screen for one second.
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
            // The item is read again once the last of the creature's own abilities is applied.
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
            // A creature ability can transfer or remove an equipped item.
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
