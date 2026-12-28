using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// In a real-time fight, goes after the hostile the others of its side fight, and first the one their player strikes, the one that presses a hurt friend or the one that strikes it,
    /// until there is no room left around it. It looks again at each decision. Nothing in a fight in turns.
    /// </summary>
    public sealed class CombatShareTargetBehavior : CombatPickTargetBehavior
    {
        private const float SharedWorth = 15f;
        private const float PlayerWorth = 25f;
        private const float CrowdedWorth = -30f;
        // For the one whose blows it takes.
        private const float StrikerWorth = 30f;
        // For a friend that is about to fall.
        private const float PressedFriendWorth = 80f;
        // It doesn't leave its target for one that is hardly better.
        private const float KeptWorth = 10f;

        public CombatShareTargetBehavior()
            : base("Combat Share Target")
        {
        }

        public override AIBehavior Copy()
        {
            CombatShareTargetBehavior Clone = new CombatShareTargetBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter() || !Params.Owner.Combat.CombatEncounter.RealTime || Params.Owner.Combat.Tactics.HasFocusTarget())
            {
                return ListSteps;
            }

            // Even the nearest one: it stays its target when another one comes a little closer.
            PlayerCharacter BestTarget = GetAIBestTarget();
            if (BestTarget != null && BestTarget != Params.Owner.Combat.Tactics.GetFocusTarget())
            {
                ListSteps.Add(new CombatPickTargetStep(Params.Owner, BestTarget));
            }

            return ListSteps;
        }

        protected override float GetAIWorth(PlayerCharacter Hostile)
        {
            PlayerCharacter Owner = Params.Owner;
            ActionCombat Combat = Owner.Combat.CombatEncounter.Action;
            ActionTeam Team = Combat.Team;
            int OtherFoes = Team.CountFoes(Owner, Hostile);
            float Worth = OtherFoes * SharedWorth;
            if (OtherFoes > ActionTeam.GetFrontPlaces(Hostile))
            {
                Worth = CrowdedWorth;
            }

            if (Team.IsFoeOfPlayer(Owner, Hostile))
            {
                Worth += PlayerWorth;
            }

            if (Combat.GetFighter(Owner).IsPressedBy(Hostile))
            {
                Worth += StrikerWorth;
            }

            if (Hostile == GetAITarget())
            {
                Worth += KeptWorth;
            }

            return Worth + GetAIPressedFriendWounds(Hostile) * PressedFriendWorth;
        }

        // How hurt the friend the hostile presses is, from 0 to 1. The worst when it presses several.
        private float GetAIPressedFriendWounds(PlayerCharacter Hostile)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            float WorstWounds = 0f;
            foreach (PlayerCharacter Friend in Encounter.Fight.Bodies)
            {
                if (!Encounter.Fight.Relations.IsAllied(Friend, Params.Owner))
                {
                    continue;
                }

                float Wounds = SituationAI.GetWounds(Friend);
                if (Wounds > WorstWounds && Encounter.GetAIStrikeWeapon(Hostile, Friend) != null)
                {
                    WorstWounds = Wounds;
                }
            }

            return WorstWounds;
        }
    }
}
