using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A shield a spell gives the creatures it affects, as a shield of force, of fire or of bone: raised, it adds its bonus to their AC, and Shield Block uses its
    /// Hardness; one with Hit Points takes the damage left after its Hardness and is destroyed at 0. Gathered by the Spell Shield effect at the Spell Cast moment
    /// (the cast context's Shield), then copied to the lasting spell, whose shield it is (ShieldBlock).
    /// </summary>
    public sealed class SpellShield
    {
        public bool IsRequested;
        // The circumstance bonus to AC the raised shield gives.
        public int RaisedBonus;
        public int Hardness;
        // The shield has Hit Points of its own, without a Broken Threshold. A shield without them can't be destroyed, as a shield of force that ends when it blocks.
        public bool HasHitPoints;
        public int MaxHitPoints;
        public int HitPoints;
        public bool IsDestroyed;
        // The damage types, separated by |, the shield takes no damage from, as Fire for a shield of fire.
        public string ImmuneDamageTypes;
        // The damage types, separated by |, the shield is harder against, and by how much, as 2 against Piercing|Slashing for a shield of bone.
        public string HardierAgainstTypes;
        public int HardierAgainstBonus;
        // The trait of an effect the shield's Hardness is halved against, as Water for a shield of fire. Empty for none.
        public string HalvedAgainstTrait;
        // The shield blocks the damage of any spell or magical effect, not only the physical damage of an attack.
        public bool BlocksMagicalDamage;
        // Casting the spell raises the shield, and so does Sustaining it the first time each round, when the spell says so.
        public bool RaisedOnCast;
        public bool RaisedOnSustain;
        // A destroyed shield comes back whole when the spell is Sustained, as a shield of bone.
        public bool RecreatedOnSustain;
        // The spell ends once the shield blocks, and its user can't cast it again for this many rounds, as a shield of force.
        public bool EndsSpellOnBlock;
        public int RecastDelayRounds;
        // It stands before each creature the spell affects: it stays raised without an action, and a block that ends the spell only ends it for the creature it protected.
        public bool StandsByItself;
        // What a block does to the attacker: the damage, the save against it (empty for none), and when: only against a melee attack that is unarmed or made by
        // an adjacent attacker, as a shield of fire, or only against an attacker within this distance, as a shield of glass that shatters. 0 for any distance.
        public readonly List<DamagePacket> ListRetaliation;
        public string RetaliationSave;
        public bool RetaliatesOnlyAdjacentOrUnarmed;
        public int RetaliationWithinFeet;

        public SpellShield()
        {
            ListRetaliation = new List<DamagePacket>();
            ImmuneDamageTypes = string.Empty;
            HardierAgainstTypes = string.Empty;
            HalvedAgainstTrait = string.Empty;
            RetaliationSave = string.Empty;
        }

        public void Clear()
        {
            IsRequested = false;
            RaisedBonus = 0;
            Hardness = 0;
            HasHitPoints = false;
            MaxHitPoints = 0;
            HitPoints = 0;
            IsDestroyed = false;
            ImmuneDamageTypes = string.Empty;
            HardierAgainstTypes = string.Empty;
            HardierAgainstBonus = 0;
            HalvedAgainstTrait = string.Empty;
            BlocksMagicalDamage = false;
            RaisedOnCast = false;
            RaisedOnSustain = false;
            RecreatedOnSustain = false;
            EndsSpellOnBlock = false;
            RecastDelayRounds = 0;
            StandsByItself = false;
            ListRetaliation.Clear();
            RetaliationSave = string.Empty;
            RetaliatesOnlyAdjacentOrUnarmed = false;
            RetaliationWithinFeet = 0;
        }

        // A destroyed shield whole again, as a shield of bone made anew.
        public void Recreate()
        {
            IsDestroyed = false;
            HitPoints = MaxHitPoints;
        }

        // The lasting spell's own copy: the cast context's shield is filled again by the next cast.
        public SpellShield Copy()
        {
            SpellShield NewShield = new SpellShield();
            NewShield.IsRequested = IsRequested;
            NewShield.RaisedBonus = RaisedBonus;
            NewShield.Hardness = Hardness;
            NewShield.HasHitPoints = HasHitPoints;
            NewShield.MaxHitPoints = MaxHitPoints;
            NewShield.HitPoints = HitPoints;
            NewShield.IsDestroyed = IsDestroyed;
            NewShield.ImmuneDamageTypes = ImmuneDamageTypes;
            NewShield.HardierAgainstTypes = HardierAgainstTypes;
            NewShield.HardierAgainstBonus = HardierAgainstBonus;
            NewShield.HalvedAgainstTrait = HalvedAgainstTrait;
            NewShield.BlocksMagicalDamage = BlocksMagicalDamage;
            NewShield.RaisedOnCast = RaisedOnCast;
            NewShield.RaisedOnSustain = RaisedOnSustain;
            NewShield.RecreatedOnSustain = RecreatedOnSustain;
            NewShield.EndsSpellOnBlock = EndsSpellOnBlock;
            NewShield.RecastDelayRounds = RecastDelayRounds;
            NewShield.StandsByItself = StandsByItself;
            NewShield.ListRetaliation.AddRange(ListRetaliation);
            NewShield.RetaliationSave = RetaliationSave;
            NewShield.RetaliatesOnlyAdjacentOrUnarmed = RetaliatesOnlyAdjacentOrUnarmed;
            NewShield.RetaliationWithinFeet = RetaliationWithinFeet;
            return NewShield;
        }
    }
}
