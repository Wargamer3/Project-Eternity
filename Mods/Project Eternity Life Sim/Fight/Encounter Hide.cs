namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hide: one secret Stealth check, compared to the Perception DC of each other combatant, allies included, that observes the creature but that it has cover
    // or greater cover against or is concealed from. Standard cover gives +2 and greater cover +4. The creature becomes hidden from those it beats and stays hidden from
    // or undetected by the others. The log says only that it hides.
    public static class EncounterHide
    {
        // True when Hide can make the creature hidden from at least one other combatant.
        public static bool CanHide(Skirmish Fight, PlayerCharacter Creature)
        {
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (CanHideFrom(Fight, Observer, Creature))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool Use(OverworldEncounter Encounter, PlayerCharacter Creature, CharacterCapability Capability, int Cost, int Natural)
        {
            Skirmish Fight = Encounter.Fight;
            if (!Encounter.CanAct(Creature) || !Encounter.HasEncounterCapability(Creature, Capability) || Creature.Combat.ActionsLeft < Cost)
            {
                Fight.LastResult = "Cannot Hide now.";
                return false;
            }

            Creature.Combat.SpendStealthyEncounterActions(Cost);
            CreatureAction HideAction = new CreatureAction(Fight, Creature, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            Fight.StartAction(HideAction, new EncounterHideAction(Fight, Creature, Capability.Name, Natural));
            return true;
        }

        // What the action does once its start is over.
        public static void RollAgainstObservers(Skirmish Fight, PlayerCharacter Creature, string ActionName, int Natural)
        {
            Fight.Report(new CombatLogLine().AddCombatant(Creature).AddText(" used ").AddAction(ActionName).AddText("."));
            CheckAgainstEachDC StealthCheck = new CheckAgainstEachDC(Creature, CheckEvent.CheckKinds.Skill, "Stealth", Natural, "Hide");
            // The result that counts is the one against its foes, when some can see it: an ally that still does changes nothing.
            bool HidesFromFoes = HasHostileObserver(Fight, Creature);
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (!CanHideFrom(Fight, Observer, Creature))
                {
                    continue;
                }

                int CoverBonus = StealthRules.GetCoverBonus(Fight, Observer, Creature);
                StrikeDegree Degree = StealthRules.RollStealth(Creature, StealthCheck, CoverBonus, Observer);
                if (StealthCheck.RerollsFailure(Degree))
                {
                    Degree = StealthRules.RollStealth(Creature, StealthCheck, CoverBonus, Observer);
                }

                if (!HidesFromFoes || Fight.Relations.IsHostile(Creature, Observer))
                {
                    StealthCheck.NoteDegree(Degree);
                }

                if (Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess)
                {
                    Fight.Awareness.NoteStealth(Observer, Creature, EncounterAwareness.DetectionStates.Hidden);
                }
            }

            StealthCheck.OfferResult();
        }

        private static bool HasHostileObserver(Skirmish Fight, PlayerCharacter Creature)
        {
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (Fight.Relations.IsHostile(Creature, Observer) && CanHideFrom(Fight, Observer, Creature))
                {
                    return true;
                }
            }

            return false;
        }

        // Another living combatant that observes the creature, which has cover against it or is concealed from it.
        public static bool CanHideFrom(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            return Observer != Creature && Observer.CurrentHP > 0 && EncounterAwareness.GetDetectionState(Fight, Observer, Creature) == EncounterAwareness.DetectionStates.Observed
                && StealthRules.CanHideFrom(Fight, Observer, Creature);
        }
    }
}
