using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What an Athletics maneuver that knocks its target down or holds it is worth to the AI: what the target would lose until it stands up or gets free, on its next turn, less
    // what falling on a critical failure would cost the creature that attempts it (WeakenedCreatureAI).
    public static class ManeuverWeakeningAI
    {
        private const string FallConditionName = "Prone";

        public static int GetAIWeakening(Skirmish Fight, PlayerCharacter ManeuverUser, PlayerCharacter Target, AIDegreeOdds Odds, ManeuverHarm SuccessHarm, ManeuverHarm CriticalHarm)
        {
            WeakenedCreatureAI WeakenedTarget = new WeakenedCreatureAI(Fight, ManeuverUser, Target);
            AddHarm(WeakenedTarget, Target, SuccessHarm);
            WeakenedTarget.AddDegree(Odds.GetNaturals(StrikeDegree.Success));
            AddHarm(WeakenedTarget, Target, CriticalHarm);
            WeakenedTarget.AddDegree(Odds.GetNaturals(StrikeDegree.CriticalSuccess));
            return Math.Max(0, WeakenedTarget.GetWorth() - GetAIFallCost(Fight, ManeuverUser, Target, Odds));
        }

        // What falling on a critical failure would cost the one that attempts the maneuver.
        public static int GetAIFallCost(Skirmish Fight, PlayerCharacter ManeuverUser, PlayerCharacter Target, AIDegreeOdds Odds)
        {
            return GetAICriticalFailureCost(Fight, ManeuverUser, Target, Odds, FallConditionName);
        }

        // What the condition a critical failure gives the one that attempts the maneuver would cost it.
        public static int GetAICriticalFailureCost(Skirmish Fight, PlayerCharacter ManeuverUser, PlayerCharacter Target, AIDegreeOdds Odds, string ConditionName)
        {
            WeakenedCreatureAI FallenUser = new WeakenedCreatureAI(Fight, Target, ManeuverUser);
            AddHarm(FallenUser, ManeuverUser, new ManeuverHarm(ConditionName, 0));
            FallenUser.AddDegree(Odds.GetNaturals(StrikeDegree.CriticalFailure));
            return FallenUser.GetWorth();
        }

        private static void AddHarm(WeakenedCreatureAI WeakenedCreature, PlayerCharacter Creature, ManeuverHarm GivenHarm)
        {
            WeakenedCreature.AddLostHitPoints(GivenHarm.Damage);
            if (Creature.Combat.IsImmune(GivenHarm.ConditionName))
            {
                return;
            }

            RollCondition GivenCondition = new RollCondition();
            GivenCondition.Name = GivenHarm.ConditionName;
            BattleCondition.Ensure(GivenCondition);
            GivenCondition.Rounds = 1;
            WeakenedCreature.AddCondition(GivenCondition);
        }
    }
}
