using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Executes one ability event for the creature selected in the battle context.</summary>
    internal sealed class BattleAbilitySequence
    {
        private readonly SorcererStreetBattleContext Battle;
        private string Requirement;
        private List<SkillActivationContext> ListPendingAbility;
        public bool IsInvaderTurn;

        public bool HasPendingAbility
        {
            get
            {
                return ListPendingAbility.Count > 0;
            }
        }
        public SkillActivationContext CurrentAbility
        {
            get
            {
                return ListPendingAbility[0];
            }
        }

        public BattleAbilitySequence(SorcererStreetBattleContext Battle)
        {
            this.Battle = Battle;
            ListPendingAbility = new List<SkillActivationContext>();
        }

        public void Reset()
        {
            ListPendingAbility.Clear();
        }

        public bool StartAbilities(string Requirement)
        {
            Reset();
            this.Requirement = Requirement;
            IsInvaderTurn = Battle.SelfCreature == Battle.InvaderCreature;
            if (Requirement == BattleAttackRules.BoostRequirement)
            {
                ListPendingAbility = Battle.GetBoostActivation(Requirement);
            }
            else
            {
                ListPendingAbility = Battle.GetAvailableActivation(Requirement);
            }
            return ListPendingAbility.Count > 0;
        }

        public void ApplyCurrentAbility()
        {
            Battle.ListActivatedEffect.Clear();
            Battle.ActivateSkill(CurrentAbility);
        }

        public void AdvanceToNextAbility()
        {
            bool CreatureAbilityApplied = !CurrentAbility.ActivatedByItem;
            ListPendingAbility.RemoveAt(0);
            if (CreatureAbilityApplied)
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
            Battle.SetCreatures(Battle.InvaderCreature, Battle.DefenderCreature);
            Battle.ListActivatedEffect.Clear();
        }

        private void RefreshItemAbilities()
        {
            // A creature ability can transfer or remove an equipped item.
            for (int A = ListPendingAbility.Count - 1; A >= 0; A--)
            {
                if (ListPendingAbility[A].ActivatedByItem)
                {
                    ListPendingAbility.RemoveAt(A);
                }
            }
            foreach (SkillActivationContext Ability in Battle.GetAvailableActivation(Requirement))
            {
                if (Ability.ActivatedByItem)
                {
                    ListPendingAbility.Add(Ability);
                }
            }
        }
    }
}
