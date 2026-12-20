using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What triggered a reaction: the creature whose action did, as an attacker, a mover or the source of damage, the creatures its attack targets or its effect
    // would damage, and for an attack what it is made with.
    public sealed class ReactionTrigger
    {
        public readonly PlayerCharacter TriggeringCreature;
        // The creature the triggering attack targets or the triggering effect would damage. Null for a trigger that threatens no creature, as a move.
        public readonly PlayerCharacter ThreatenedCreature;
        // Every creature the triggering effect threatens, the threatened creature first, as all the creatures an area would damage. Empty for a move.
        public readonly List<PlayerCharacter> ListThreatenedCreature;
        // What the triggering attack is made with (GetAttackSource). Empty for a trigger other than an attack.
        public readonly string AttackSource;

        public ReactionTrigger(PlayerCharacter TriggeringCreature, List<PlayerCharacter> ListThreatenedCreature, string AttackSource)
        {
            this.TriggeringCreature = TriggeringCreature;
            this.ListThreatenedCreature = ListThreatenedCreature;
            this.AttackSource = AttackSource;
            if (ListThreatenedCreature.Count > 0)
            {
                ThreatenedCreature = ListThreatenedCreature[0];
            }
        }

        // An attack, or another effect that threatens one creature.
        public ReactionTrigger(PlayerCharacter TriggeringCreature, PlayerCharacter ThreatenedCreature, string AttackSource)
            : this(TriggeringCreature, CreateList(ThreatenedCreature), AttackSource)
        {
        }

        // A move or another trigger that threatens no creature.
        public ReactionTrigger(PlayerCharacter TriggeringCreature)
            : this(TriggeringCreature, new List<PlayerCharacter>(), "")
        {
        }

        private static List<PlayerCharacter> CreateList(PlayerCharacter ThreatenedCreature)
        {
            List<PlayerCharacter> ListThreatenedCreature = new List<PlayerCharacter>();
            ListThreatenedCreature.Add(ThreatenedCreature);
            return ListThreatenedCreature;
        }

        // What an attack is made with: the weapon, spell or ability named, and whether the attack is ranged. A penalty to the same attack, as a recoil's,
        // counts for the attacks with the same source.
        public static string GetAttackSource(string AttackName, bool IsRanged)
        {
            if (IsRanged)
            {
                return AttackName + " (ranged)";
            }

            return AttackName + " (melee)";
        }
    }
}
