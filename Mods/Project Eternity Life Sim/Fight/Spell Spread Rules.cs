using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The enemies an action also catches around its target, as those a creature is swung into: one its user chooses near the target, and every one near its user.
    /// </summary>
    public sealed class SpellSpreadRules
    {
        // How far from the target the second one is, from edge to edge. 0 for an action that lets its user choose none.
        public int SecondTargetFeet;
        // Every other enemy this close to the user is caught too. 0 for none.
        public int UserFeet;
        // The spell jumps from each creature to another enemy this far from it, as a lightning bolt. 0 for one that doesn't.
        public int JumpFeet;

        public void Clear()
        {
            SecondTargetFeet = 0;
            UserFeet = 0;
            JumpFeet = 0;
        }

        public void Extend(int SecondTargetFeet, int UserFeet)
        {
            this.SecondTargetFeet = Math.Max(this.SecondTargetFeet, SecondTargetFeet);
            this.UserFeet = Math.Max(this.UserFeet, UserFeet);
        }

        public bool IsSecondTarget(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter MainTarget, PlayerCharacter Creature)
        {
            return SecondTargetFeet > 0 && Creature != MainTarget && IsFoe(Fight, SpellUser, Creature)
                && CombatFrame.Distance(MainTarget, Creature) <= OverworldEncounter.GetReachUnits(MainTarget, Creature, SecondTargetFeet);
        }

        // True when the spell can jump from the last of the creatures to this one, which it hasn't struck yet.
        public bool IsNextJump(Skirmish Fight, PlayerCharacter SpellUser, List<PlayerCharacter> ListStruckCreature, PlayerCharacter Creature)
        {
            PlayerCharacter LastCreature = ListStruckCreature[ListStruckCreature.Count - 1];
            return !ListStruckCreature.Contains(Creature) && IsFoe(Fight, SpellUser, Creature)
                && CombatFrame.Distance(LastCreature, Creature) <= OverworldEncounter.GetReachUnits(LastCreature, Creature, JumpFeet) && Fight.HasLineOfEffect(LastCreature, Creature);
        }

        // The chosen creatures, then every other enemy near the user.
        public List<PlayerCharacter> GetCaughtCreatures(Skirmish Fight, PlayerCharacter SpellUser, List<PlayerCharacter> ListTarget)
        {
            if (UserFeet <= 0)
            {
                return ListTarget;
            }

            List<PlayerCharacter> ListCaughtCreature = new List<PlayerCharacter>(ListTarget);
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsNearUser = IsFoe(Fight, SpellUser, Combatant) && CombatFrame.Distance(SpellUser, Combatant) <= OverworldEncounter.GetReachUnits(SpellUser, Combatant, UserFeet);
                if (IsNearUser && !ListCaughtCreature.Contains(Combatant))
                {
                    ListCaughtCreature.Add(Combatant);
                }
            }

            return ListCaughtCreature;
        }

        private static bool IsFoe(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            return Creature != SpellUser && Creature.CurrentHP > 0 && Fight.Relations.IsHostile(SpellUser, Creature);
        }
    }
}
