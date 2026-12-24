namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeAugmentation
    {
        public readonly int StatusBonus;
        public readonly int ActivityActionCost;
        public readonly DamagePacket ExtraDamage;
        public readonly Trait DamageTrait;
        public readonly bool IgnoresCover;
        public readonly bool IgnoresConcealment;
        public readonly bool IgnoresResistance;
        public readonly int HardnessDivisor;
        // Weapon damage dice added to the Strike when it hits.
        public readonly int ExtraWeaponDice;
        // The spell that has its user make the Strike. Null for any other Strike.
        public readonly SpellStrike MadeStrike;

        public StrikeAugmentation(int StatusBonus, DamagePacket ExtraDamage)
            : this(StatusBonus, ExtraDamage, null)
        {
        }

        public StrikeAugmentation(int StatusBonus, DamagePacket ExtraDamage, Trait DamageTrait, int ActivityActionCost = 0)
            : this(StatusBonus, ExtraDamage, DamageTrait, false, false, ActivityActionCost)
        {
        }

        public StrikeAugmentation(bool IgnoresCover, bool IgnoresConcealment)
            : this(0, null, null, IgnoresCover, IgnoresConcealment)
        {
        }

        public StrikeAugmentation(bool IgnoresResistance, int HardnessDivisor)
            : this(0, null, null, false, false, 0, IgnoresResistance, HardnessDivisor)
        {
        }

        public StrikeAugmentation(int ExtraWeaponDice, int ActivityActionCost)
            : this(0, null, null, false, false, ActivityActionCost, false, 1, ExtraWeaponDice)
        {
        }

        public StrikeAugmentation(SpellStrike MadeStrike)
            : this(0, null, null, false, false)
        {
            this.MadeStrike = MadeStrike;
        }

        private StrikeAugmentation(int StatusBonus, DamagePacket ExtraDamage, Trait DamageTrait, bool IgnoresCover, bool IgnoresConcealment,
            int ActivityActionCost = 0, bool IgnoresResistance = false, int HardnessDivisor = 1, int ExtraWeaponDice = 0)
        {
            this.ExtraWeaponDice = ExtraWeaponDice;
            this.StatusBonus = StatusBonus;
            this.ActivityActionCost = ActivityActionCost;
            this.ExtraDamage = ExtraDamage;
            this.DamageTrait = DamageTrait;
            this.IgnoresCover = IgnoresCover;
            this.IgnoresConcealment = IgnoresConcealment;
            this.IgnoresResistance = IgnoresResistance;
            this.HardnessDivisor = HardnessDivisor;
        }
    }
}
