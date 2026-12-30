namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the senses of an observer other than sight, and the limits its conditions put on its senses, change about how it detects a creature.
    public static class SenseRules
    {
        // The observer perceives nothing farther than the value of the condition, in feet.
        public const string PerceivesWithinValueFlag = "PerceivesWithinValue";
        // The imprecise senses of the observer are precise.
        public const string SharpensSensesFlag = "SharpensSenses";
        // The observer sees light one step lower than it is.
        public const string SeesDimmerLightFlag = "SeesDimmerLight";

        // How the observer detects the creature with all its senses, when its sight alone detects it so.
        public static EncounterAwareness.DetectionStates GetSensedState(PlayerCharacter Observer, PlayerCharacter Creature, EncounterAwareness.DetectionStates SeenState)
        {
            if (IsBeyondPerception(Observer, Creature))
            {
                return EncounterAwareness.DetectionStates.Undetected;
            }

            if (Observer.ActiveSpells.HasMutedSenses())
            {
                return GetStateFromAfar(Observer, Creature, SeenState);
            }

            if (SeenState == EncounterAwareness.DetectionStates.Observed)
            {
                return SeenState;
            }

            if (SensesPrecisely(Observer, Creature))
            {
                return EncounterAwareness.DetectionStates.Observed;
            }

            if (Observer.ActiveSpells.SensesCreature(Creature, false) || Observer.ActiveSpells.HearsFromAfar(Creature))
            {
                return EncounterAwareness.DetectionStates.Hidden;
            }

            return SeenState;
        }

        // The observer looks from somewhere else and senses nothing around its body: what it doesn't see from there is hidden, as to one that is blinded.
        private static EncounterAwareness.DetectionStates GetStateFromAfar(PlayerCharacter Observer, PlayerCharacter Creature, EncounterAwareness.DetectionStates SeenState)
        {
            if (SeenState == EncounterAwareness.DetectionStates.Observed && !RangedCover.HasSightOf(Observer, Creature))
            {
                return EncounterAwareness.DetectionStates.Hidden;
            }

            return SeenState;
        }

        // True when a sense tells the observer where the creature is as well as clear sight would, whatever hides the creature from its eyes.
        public static bool SensesPrecisely(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            return Observer.ActiveSpells.SensesCreature(Creature, !Observer.Combat.HasFlag(SharpensSensesFlag)) && !IsBeyondPerception(Observer, Creature);
        }

        private static bool IsBeyondPerception(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            foreach (ActiveCondition HeldCondition in Observer.Combat.Conditions)
            {
                if (BattleCondition.Listed(HeldCondition.Flag, PerceivesWithinValueFlag) && CombatFrame.Distance(Observer, Creature) > PracticeMath.ToUnits(HeldCondition.Value))
                {
                    return true;
                }
            }

            return false;
        }

        // The light on a creature as the observer sees it.
        public static EncounterLight.LightLevels GetSeenLight(PlayerCharacter Observer, EncounterLight.LightLevels Light)
        {
            if (!Observer.Combat.HasFlag(SeesDimmerLightFlag))
            {
                return Light;
            }

            if (Light == EncounterLight.LightLevels.Bright)
            {
                return EncounterLight.LightLevels.Dim;
            }

            return EncounterLight.LightLevels.Darkness;
        }
    }
}
