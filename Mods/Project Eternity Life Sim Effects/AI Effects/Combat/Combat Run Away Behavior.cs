using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// In a real-time fight in a dungeon, a badly hurt creature, or a hurt one whose friends all fell, runs away to another room (ActionPursuit). It fights to the end once it was caught
    /// on the way, or when no room is left to run to. Nothing in a fight in turns.
    /// </summary>
    public sealed class CombatRunAwayBehavior : CombatTurnBehavior
    {
        private const float BadlyHurtShare = .3f;
        private const float HurtShare = .6f;

        public CombatRunAwayBehavior()
            : base("Combat Run Away", 71)
        {
        }

        public override AIBehavior Copy()
        {
            CombatRunAwayBehavior Clone = new CombatRunAwayBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter() || !Params.Owner.Combat.CombatEncounter.RealTime || Params.Owner.Combat.Tactics.Posture != CombatTactics.Postures.Free || Params.Owner.Combat.Owner != null)
            {
                return ListSteps;
            }

            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (!Encounter.CanUseStride(Owner))
            {
                return ListSteps;
            }

            ActionPursuit Pursuit = Encounter.Action.Pursuit;
            if (Pursuit.IsRunningAway(Owner) || (HasEnough(Encounter, Owner) && Pursuit.CanRunAway(Owner) && Pursuit.RunAway(Owner)))
            {
                ListSteps.Add(new CombatRunAwayStep(Owner, Encounter));
            }

            return ListSteps;
        }

        private static bool HasEnough(OverworldEncounter Encounter, PlayerCharacter Owner)
        {
            float LifeShare = Convert.ToSingle(Owner.CurrentHP) / Owner.MaxHP;
            if (LifeShare <= BadlyHurtShare)
            {
                return true;
            }

            bool HasLostFriend = false;
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant == Owner || Combatant.Combat.Owner != null || !Encounter.Fight.Relations.IsAlly(Owner, Combatant))
                {
                    continue;
                }

                if (Combatant.CurrentHP > 0)
                {
                    return false;
                }

                HasLostFriend = true;
            }

            return HasLostFriend && LifeShare <= HurtShare;
        }
    }

    public sealed class CombatRunAwayStep : CombatTurnStep
    {
        public CombatRunAwayStep(PlayerCharacter Owner, OverworldEncounter Encounter)
            : base("Run Away", Owner, Encounter)
        {
        }

        protected override bool UseTurnAction()
        {
            Encounter.Action.GetBrain(Owner).OrderRun(ArenaGround.GetLocalPosition(Owner, Encounter.Action.Pursuit.GetRefuge(Owner)));
            return true;
        }

        protected override AutomatedAction Copy()
        {
            return new CombatRunAwayStep(Owner, Encounter);
        }
    }
}
