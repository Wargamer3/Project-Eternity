using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Point Out: the user shows a creature it detects to its allies. Each ally that sees the user and has the creature undetected learns its space:
    // the creature becomes hidden to it.
    public static class EncounterPointOut
    {
        // The creatures the user can point out: those it doesn't have undetected and that an ally who sees the user has undetected.
        public static List<PlayerCharacter> GetTargets(Skirmish Fight, PlayerCharacter User)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter Creature in Fight.Bodies)
            {
                if (Creature != User && Creature.CurrentHP > 0 && EncounterAwareness.CanTarget(Fight, User, Creature) && HasInformedAlly(Fight, User, Creature))
                {
                    ListTarget.Add(Creature);
                }
            }

            return ListTarget;
        }

        public static bool Use(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability Capability, int Cost, PlayerCharacter Target)
        {
            Skirmish Fight = Encounter.Fight;
            if (!Encounter.CanAct(User) || !Encounter.HasEncounterCapability(User, Capability) || User.Combat.ActionsLeft < Cost || !GetTargets(Fight, User).Contains(Target))
            {
                Fight.LastResult = "Cannot Point Out this creature now.";
                return false;
            }

            User.Combat.SpendEncounterActions(Cost);
            if (FightRoll.FailsTraitFlatCheck(Fight, User, Capability.ListTraitsRelativePath))
            {
                Fight.Report(new CombatLogLine().AddCombatant(User).AddText(" used ").AddAction(Capability.Name).AddText(": ").AddCondition("flat check failed").AddText("."));
                return true;
            }

            Fight.StartSequence(new EncounterPointOutAction(Encounter, User, Capability, Target), User);
            return true;
        }

        // What the action does once nobody stopped it.
        public static void InformAllies(Skirmish Fight, PlayerCharacter User, CharacterCapability Capability, PlayerCharacter Target)
        {
            Fight.Report(new CombatLogLine().AddCombatant(User).AddText(" used ").AddAction(Capability.Name).AddText(" on ").AddCombatant(Target).AddText("."));
            foreach (PlayerCharacter Ally in Fight.Bodies)
            {
                if (IsInformedAlly(Fight, User, Ally, Target))
                {
                    Fight.Awareness.NoteFound(Ally, Target, EncounterAwareness.DetectionStates.Hidden);
                }
            }
        }

        private static bool HasInformedAlly(Skirmish Fight, PlayerCharacter User, PlayerCharacter Target)
        {
            foreach (PlayerCharacter Ally in Fight.Bodies)
            {
                if (IsInformedAlly(Fight, User, Ally, Target))
                {
                    return true;
                }
            }

            return false;
        }

        // A living ally of the user that sees it and has the target undetected.
        private static bool IsInformedAlly(Skirmish Fight, PlayerCharacter User, PlayerCharacter Ally, PlayerCharacter Target)
        {
            return Ally != User && Ally != Target && Ally.CurrentHP > 0 && !Fight.Relations.IsHostile(User, Ally) && ConditionRules.SeesCreature(Ally, User)
                && EncounterAwareness.GetDetectionState(Fight, Ally, Target) == EncounterAwareness.DetectionStates.Undetected;
        }
    }
}
