using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell makes the creature it reached take actions for its user, from where that creature stands: the actions are spells of the spell user.
    public sealed class SpellPuppetFollowUp : SpellFollowUp
    {
        private const float PuppetReachFeet = 5f;

        private readonly List<string> ListActionPath;

        public SpellPuppetFollowUp(List<string> ListActionPath)
        {
            this.ListActionPath = ListActionPath;
        }

        // What the actions deal the friend that stands beside the puppet. Nothing when it is alone.
        public override int GetAIDamage(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            PlayerCharacter StruckFriend = GetFriendBeside(SpellUser, Creature);
            if (StruckFriend == null)
            {
                return 0;
            }

            int AverageDamage = 0;
            foreach (string ActionPath in ListActionPath)
            {
                AverageDamage += GetAIActionDamage(SpellUser, ActionPath, StruckFriend);
            }

            return AverageDamage;
        }

        private static PlayerCharacter GetFriendBeside(PlayerCharacter SpellUser, PlayerCharacter Puppet)
        {
            Skirmish Fight = SpellUser.Combat.CombatEncounter.Fight;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsOtherFoe = Combatant != Puppet && Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(SpellUser, Combatant);
                if (IsOtherFoe && CombatFrame.Distance(Puppet, Combatant) <= OverworldEncounter.GetReachUnits(Puppet, Combatant, PuppetReachFeet))
                {
                    return Combatant;
                }
            }

            return null;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            foreach (PlayerCharacter Puppet in ListReachedCreature)
            {
                if (Puppet.CurrentHP > 0)
                {
                    ListSequence.Add(new EncounterIncarnateActions(Fight, SpellCastContext.LastingSpell, ListActionPath, Puppet, false));
                }
            }

            return new EncounterOrderedSequences(ListSequence);
        }
    }
}
