using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// In a real-time fight in a dungeon, a creature whose leader fell, or whose side lost half of its own, runs to those of another room and brings them back (ActionReinforcements).
    /// One goes at a time, and none comes back when it is stopped on the way. Nothing in a fight in turns.
    /// </summary>
    public sealed class CombatFetchHelpBehavior : CombatTurnBehavior
    {
        public CombatFetchHelpBehavior()
            : base("Combat Fetch Help", 72)
        {
        }

        public override AIBehavior Copy()
        {
            CombatFetchHelpBehavior Clone = new CombatFetchHelpBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter() || !Params.Owner.Combat.CombatEncounter.RealTime || Params.Owner.Combat.Tactics.Posture != CombatTactics.Postures.Free)
            {
                return ListSteps;
            }

            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (!Encounter.CanUseStride(Owner))
            {
                return ListSteps;
            }

            ActionReinforcements Reinforcements = Encounter.Action.Reinforcements;
            if (Reinforcements.IsMessenger(Owner) || (NeedsHelp(Encounter, Owner) && Reinforcements.HasHelpToFetch(Owner)))
            {
                ListSteps.Add(new CombatFetchHelpStep(Owner, Encounter));
            }

            return ListSteps;
        }

        private static bool NeedsHelp(OverworldEncounter Encounter, PlayerCharacter Owner)
        {
            if (Encounter.Action.Morale.IsShaken(Owner))
            {
                return true;
            }

            int FriendCount = 1;
            int FallenCount = 0;
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant.Combat.Owner != null || !Encounter.Fight.Relations.IsAlly(Owner, Combatant))
                {
                    continue;
                }

                FriendCount++;
                if (Combatant.CurrentHP <= 0)
                {
                    FallenCount++;
                }
            }

            return FallenCount * 2 >= FriendCount;
        }
    }

    public sealed class CombatFetchHelpStep : CombatTurnStep
    {
        public CombatFetchHelpStep(PlayerCharacter Owner, OverworldEncounter Encounter)
            : base("Fetch Help", Owner, Encounter)
        {
        }

        protected override bool UseTurnAction()
        {
            ActionReinforcements Reinforcements = Encounter.Action.Reinforcements;
            if (!Reinforcements.IsMessenger(Owner))
            {
                Reinforcements.SendMessenger(Owner);
            }

            Encounter.Action.GetBrain(Owner).OrderRun(CombatFrame.PositionSeenBy(Owner, Reinforcements.GetCalledHelper()));
            return true;
        }

        protected override AutomatedAction Copy()
        {
            return new CombatFetchHelpStep(Owner, Encounter);
        }
    }
}
