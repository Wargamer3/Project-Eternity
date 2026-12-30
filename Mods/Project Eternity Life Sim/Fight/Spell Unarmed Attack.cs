using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One unarmed attack a spell gives, such as a bear's jaws or claws of ice: its damage dice and type, its weapon group, its traits such as agile, its reach, and the
    // damage it adds, such as persistent poison. In a battle form, the form gives its attack modifier and its damage bonus. Otherwise its creature Strikes with it as with
    // its other unarmed attacks.
    public sealed class SpellUnarmedAttack
    {
        public readonly string Name;
        public readonly string DamageDice;
        public string DamageType;
        public readonly Weapon.WeaponGroups WeaponGroup;
        public readonly List<string> ListTraitPath;
        public readonly int ReachFeet;
        // The file of the technique its creature strikes with.
        public string TechniqueName;
        // A ranged attack: how far it reaches, whether that is a range increment, and the bonus of its damage in a battle form. A range of 0 for a melee one.
        public int RangeFeet;
        public bool HasRangeIncrements;
        public int RangedDamageBonus;
        // The attack takes the place of the creature's fist, as one turned to wood.
        public bool ReplacesFist;
        // Its creature needs a free hand to Strike with it, as with claws that still hold things.
        public bool NeedsFreeHand;
        // Its creature Strikes with it with the best of its proficiencies in weapons and unarmed attacks, as one filled with ferocity.
        public bool UsesBestProficiency;
        // After a hit with it, its creature can spend an action to hold the creature it struck.
        public bool OffersGrab;
        // Its Strikes are spell attacks: rolled with the spell attack modifier, without an attribute on their damage.
        public bool IsSpellAttack;
        // Its creature Strikes with it only as part of the spell (SpellStrikeRules), but can still Trip and make its Strike reactions with it, as a rope a spell lashes.
        public bool StrikesOnlyWithSpell;
        // A critical failure to Trip with it keeps its creature from using it until the start of its next turn, instead of making it fall.
        public bool IsLostOnFailedTrip;
        public readonly List<DamagePacket> ListExtraDamage;

        public SpellUnarmedAttack(string Name, string DamageDice, string DamageType, Weapon.WeaponGroups WeaponGroup, List<string> ListTraitPath, int ReachFeet)
        {
            this.Name = Name;
            this.DamageDice = DamageDice;
            this.DamageType = DamageType;
            this.WeaponGroup = WeaponGroup;
            this.ListTraitPath = ListTraitPath;
            this.ReachFeet = ReachFeet;
            TechniqueName = WeaponTechnique.BareHandsName;
            ListExtraDamage = new List<DamagePacket>();
        }

        // The weapon its Strikes are made with.
        public Weapon CreateWeapon()
        {
            Weapon AttackWeapon = new Weapon();
            AttackWeapon.Name = Name;
            AttackWeapon.Damage = DamageDice;
            AttackWeapon.DamageType = DamageType;
            AttackWeapon.TechniqueName = TechniqueName;
            AttackWeapon.WeaponGroup = WeaponGroup;
            AttackWeapon.HandType = Weapon.HandTypes.OneHand;
            AttackWeapon.WeaponCategory = Weapon.WeaponCategories.Unarmed;
            AttackWeapon.WeaponType = Weapon.WeaponTypes.Melee;
            AttackWeapon.FarRange = Math.Max(5, ReachFeet) * PracticeMath.FeetToMeters;
            AttackWeapon.NearRange = AttackWeapon.FarRange;
            if (RangeFeet > 0)
            {
                AttackWeapon.WeaponType = Weapon.WeaponTypes.Range;
                AttackWeapon.FarRange = RangeFeet * PracticeMath.FeetToMeters;
                AttackWeapon.NearRange = AttackWeapon.FarRange;
                if (!HasRangeIncrements)
                {
                    AttackWeapon.MaximumStrikeRangeFeet = RangeFeet;
                }
            }

            AttackWeapon.ListTraits = new List<Trait>();
            AttackWeapon.ListTraitsRelativePath.AddRange(ListTraitPath);
            return AttackWeapon;
        }

        // The damage it adds to a Strike made with it, magical, with its dice multiplied, as by a form that doubles them.
        public void AddExtraDamage(List<DamagePacket> ListPacket, int DiceMultiplier)
        {
            foreach (DamagePacket ExtraDamage in ListExtraDamage)
            {
                DamagePacket AddedDamage = new DamagePacket();
                AddedDamage.Count = ExtraDamage.Count * DiceMultiplier;
                AddedDamage.Faces = ExtraDamage.Faces;
                AddedDamage.Flat = ExtraDamage.Flat;
                AddedDamage.Type = ExtraDamage.Type;
                AddedDamage.When = ExtraDamage.When;
                AddedDamage.IsMagical = true;
                ListPacket.Add(AddedDamage);
            }
        }
    }
}
