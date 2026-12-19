using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The turn of a creature its confused condition forces: each action Strikes a creature in reach chosen at random, ally or foe, or Strides toward one
    /// chosen at random when none is in reach. A creature that can do neither wastes its actions.
    /// </summary>
    public sealed class CombatConfusedBehavior : CombatTurnBehavior
    {
        public const string Name = "Combat Confused";

        public CombatConfusedBehavior()
            : base(Name, 1000)
        {
        }

        public override AIBehavior Copy()
        {
            CombatConfusedBehavior Clone = new CombatConfusedBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter())
            {
                return ListSteps;
            }

            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (ConditionRules.GetForcedBehaviorName(Owner) != Name || !Encounter.CanAct(Owner) || Owner.Combat.ActionsLeft <= 0)
            {
                return ListSteps;
            }

            List<PlayerCharacter> ListOtherCreature = new List<PlayerCharacter>();
            List<PlayerCharacter> ListCreatureInReach = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant == Owner || Combatant.CurrentHP <= 0)
                {
                    continue;
                }

                ListOtherCreature.Add(Combatant);
                if (Encounter.GetAIStrikeWeapon(Owner, Combatant) != null)
                {
                    ListCreatureInReach.Add(Combatant);
                }
            }

            if (ListCreatureInReach.Count > 0)
            {
                PlayerCharacter StruckCreature = ListCreatureInReach[RandomHelper.Next(ListCreatureInReach.Count)];
                ListSteps.Add(new CombatStrikeStep(Owner, Encounter, StruckCreature, Encounter.GetAIStrikeWeapon(Owner, StruckCreature)));
                return ListSteps;
            }

            if (ListOtherCreature.Count == 0 || !Encounter.CanUseStride(Owner))
            {
                return ListSteps;
            }

            PlayerCharacter ApproachedCreature = ListOtherCreature[RandomHelper.Next(ListOtherCreature.Count)];
            float StrikeNear;
            float StrikeFar;
            GetStrikeBand(out StrikeNear, out StrikeFar);
            ListSteps.Add(new CombatStrideStep(Owner, Encounter, FightStand.Choose(Owner, ApproachedCreature, StrikeNear, StrikeFar)));
            return ListSteps;
        }
    }
}
