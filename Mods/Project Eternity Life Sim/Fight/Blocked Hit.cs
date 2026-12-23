using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A hit as a shield that blocks it sees it: the damage type that deals the most of it, whether it comes from an attack, whether it is magical, melee or unarmed,
    // and the traits of what deals it.
    public sealed class BlockedHit
    {
        public readonly string DamageType;
        public readonly bool IsAttack;
        public readonly bool IsMagical;
        public readonly bool IsMelee;
        public readonly bool IsUnarmed;
        public readonly IReadOnlyList<string> ListTraitPath;
        // More damage for the shield, when the hit damages it (StrikeRoll.ObjectDamage).
        public readonly int ObjectDamage;

        public BlockedHit(string DamageType, bool IsAttack, bool IsMagical, bool IsMelee, bool IsUnarmed, IReadOnlyList<string> ListTraitPath, int ObjectDamage)
        {
            this.DamageType = DamageType;
            this.IsAttack = IsAttack;
            this.IsMagical = IsMagical;
            this.IsMelee = IsMelee;
            this.IsUnarmed = IsUnarmed;
            this.ListTraitPath = ListTraitPath;
            this.ObjectDamage = ObjectDamage;
        }

        // The hit of a spell, as its damage by type: the type that deals the most of it.
        public BlockedHit(Dictionary<string, int> DicDamageByType, bool IsAttack, bool IsMelee, IReadOnlyList<string> ListTraitPath)
        {
            DamageType = string.Empty;
            int Most = 0;
            foreach (KeyValuePair<string, int> TypeDamage in DicDamageByType)
            {
                if (TypeDamage.Value > Most)
                {
                    DamageType = TypeDamage.Key;
                    Most = TypeDamage.Value;
                }
            }

            this.IsAttack = IsAttack;
            IsMagical = true;
            this.IsMelee = IsMelee;
            this.ListTraitPath = ListTraitPath;
        }

        // The hit of a spell, as its roll gives it before the dice: the type its damage packets deal the most of on average.
        public static BlockedHit FromSpellRoll(StrikeRoll Roll, bool IsAttack, bool IsMelee)
        {
            Dictionary<string, int> DicAverageByType = new Dictionary<string, int>();
            foreach (DamagePacket SpellPacket in Roll.Packets)
            {
                int KnownDamage;
                DicAverageByType.TryGetValue(SpellPacket.Type, out KnownDamage);
                DicAverageByType[SpellPacket.Type] = KnownDamage + SpellPacket.Count * (SpellPacket.Faces + 1) / 2 + SpellPacket.Flat;
            }

            return new BlockedHit(DicAverageByType, IsAttack, IsMelee, Roll.ListSpellTraitPath);
        }

        // Bludgeoning, piercing or slashing damage from an attack, which any raised shield blocks.
        public bool IsPhysicalAttack()
        {
            return IsAttack && (DamageType == "Bludgeoning" || DamageType == "Piercing" || DamageType == "Slashing");
        }

        // True when what deals the hit has the trait, as Water.
        public bool HasTrait(string TraitName)
        {
            foreach (string TraitPath in ListTraitPath)
            {
                if (TraitPath.EndsWith("/" + TraitName) || TraitPath.Contains("/" + TraitName + " ["))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
