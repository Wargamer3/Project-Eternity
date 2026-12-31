using System.Collections.Generic;
using ProjectEternity.Core;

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
            CreatureAction PointOutAction = new CreatureAction(Fight, User, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            Fight.StartAction(PointOutAction, new EncounterPointOutAction(Encounter, User, Capability, Target));
            return true;
        }

        // What the action does once nobody stopped it.
        public static void InformAllies(Skirmish Fight, PlayerCharacter User, string ActionName, PlayerCharacter Target)
        {
            Fight.Report(new CombatLogLine().AddCombatant(User).AddText(" used ").AddAction(ActionName).AddText(" on ").AddCombatant(Target).AddText("."));
            if (!IsUnderstood(Fight, User, Target))
            {
                return;
            }

            foreach (PlayerCharacter Ally in Fight.Bodies)
            {
                if (IsInformedAlly(Fight, User, Ally, Target))
                {
                    Fight.Awareness.NoteFound(Ally, Target, EncounterAwareness.DetectionStates.Hidden);
                }
            }
        }

        // The gazes of the allies of the user slip off some creatures, whatever it says of where they are.
        private static bool IsUnderstood(Skirmish Fight, PlayerCharacter User, PlayerCharacter Target)
        {
            if (Target.Combat.PointedOutDifficulty == 0)
            {
                return true;
            }

            int Natural = RandomHelper.Next(20) + 1;
            Fight.ReportOutcome(new CombatLogLine().AddText("Pointing out ").AddCombatant(Target).AddText(": flat check ").AddNumber(Natural).AddText(" against DC " + Target.Combat.PointedOutDifficulty + "."));
            return Natural >= Target.Combat.PointedOutDifficulty;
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
            // Looking for a clear line through the walls takes much longer than the rest.
            return Ally != User && Ally != Target && Ally.CurrentHP > 0 && !Fight.Relations.IsHostile(User, Ally)
                && EncounterAwareness.GetDetectionState(Fight, Ally, Target) == EncounterAwareness.DetectionStates.Undetected && ConditionRules.SeesCreature(Ally, User);
        }
    }
}
