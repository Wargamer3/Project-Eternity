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
        // The weapon of the triggering Strike, as the one a Disarm knocks away. Null for a trigger other than a Strike.
        public readonly Weapon StrikeWeapon;
        // The spell whose save or spell attack triggered the reaction, as one a reaction counteracts. Null for a trigger other than a spell.
        public readonly TriggeringSpell Spell;
        // The hurt the triggering creature takes, as one a reaction keeps it at 1 Hit Point from. Null for a trigger other than a hurt.
        public readonly HurtEvent Hurt;
        // The death of the triggering creature, as one a reaction prevents. Null for a trigger other than a death.
        public readonly CreatureDeath Death;
        // The triggering creature's landing from a fall, as one a reaction slows. Null for a trigger other than a landing.
        public readonly FallLanding Landing;
        // The condition the triggering creature gained, as the frightened condition a reaction feeds on. Null for a trigger other than a condition.
        public readonly ActiveCondition GainedCondition;
        // The check the triggering creature rolled, as one a reaction mocks. Null for a trigger other than a check.
        public readonly CheckEvent Check;
        // The move the triggering creature finished, as one a reaction follows. Null for a trigger other than a finished move.
        public readonly CreatureMove Move;
        // The movement another creature forces on the triggering one, as one a reaction shortens. Null for a trigger other than a forced movement.
        public readonly ForcedMovement ForcedMovement;
        // The fortune or the misfortune about to change the roll of the triggering creature, as one a reaction disrupts. Null for another trigger.
        public readonly FateTwist Twist;

        public ReactionTrigger(PlayerCharacter TriggeringCreature, List<PlayerCharacter> ListThreatenedCreature, string AttackSource, Weapon StrikeWeapon, TriggeringSpell Spell,
            HurtEvent Hurt, CreatureDeath Death, FallLanding Landing, ActiveCondition GainedCondition, CheckEvent Check, CreatureMove Move)
        {
            this.TriggeringCreature = TriggeringCreature;
            this.ListThreatenedCreature = ListThreatenedCreature;
            this.AttackSource = AttackSource;
            this.StrikeWeapon = StrikeWeapon;
            this.Spell = Spell;
            this.Hurt = Hurt;
            this.Death = Death;
            this.Landing = Landing;
            this.GainedCondition = GainedCondition;
            this.Check = Check;
            this.Move = Move;
            if (ListThreatenedCreature.Count > 0)
            {
                ThreatenedCreature = ListThreatenedCreature[0];
            }
        }

        public ReactionTrigger(PlayerCharacter TriggeringCreature, List<PlayerCharacter> ListThreatenedCreature, string AttackSource, Weapon StrikeWeapon, TriggeringSpell Spell)
            : this(TriggeringCreature, ListThreatenedCreature, AttackSource, StrikeWeapon, Spell, null, null, null, null, null, null)
        {
        }

        // What happens to a creature, which triggers the reaction and is the creature it threatens: its hurt, its death, its landing, a condition it gained, a check it
        // rolled or a move it finished. The others are null.
        public ReactionTrigger(PlayerCharacter Creature, HurtEvent Hurt, CreatureDeath Death, FallLanding Landing, ActiveCondition GainedCondition, CheckEvent Check, CreatureMove Move)
            : this(Creature, CreateList(Creature), "", null, null, Hurt, Death, Landing, GainedCondition, Check, Move)
        {
        }

        public ReactionTrigger(PlayerCharacter TriggeringCreature, List<PlayerCharacter> ListThreatenedCreature, string AttackSource, Weapon StrikeWeapon)
            : this(TriggeringCreature, ListThreatenedCreature, AttackSource, StrikeWeapon, null)
        {
        }

        // An attack, or another effect that threatens one creature.
        public ReactionTrigger(PlayerCharacter TriggeringCreature, PlayerCharacter ThreatenedCreature, string AttackSource, Weapon StrikeWeapon)
            : this(TriggeringCreature, CreateList(ThreatenedCreature), AttackSource, StrikeWeapon)
        {
        }

        // An action that starts, which threatens every foe it is taken against.
        public ReactionTrigger(CreatureAction TriggeringAction)
            : this(TriggeringAction.ActingCreature, TriggeringAction.ListFoe, "", null)
        {
        }

        // A movement forced on a creature, which triggers the reaction.
        public ReactionTrigger(ForcedMovement ForcedMovement)
            : this(ForcedMovement.MovedCreature, ForcedMovement.MovedCreature, "", null)
        {
            this.ForcedMovement = ForcedMovement;
        }

        // A fortune or a misfortune about to change the roll of a creature, which triggers the reaction.
        public ReactionTrigger(FateTwist Twist)
            : this(Twist.Creature)
        {
            this.Twist = Twist;
        }

        // A move or another trigger that threatens no creature.
        public ReactionTrigger(PlayerCharacter TriggeringCreature)
            : this(TriggeringCreature, new List<PlayerCharacter>(), "", null)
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
