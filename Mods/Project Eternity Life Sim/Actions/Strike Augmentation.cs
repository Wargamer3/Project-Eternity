namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What an activity or a spell adds to one Strike it has its user make.
    public sealed class StrikeAugmentation
    {
        public readonly int StatusBonus;
        public readonly DamagePacket ExtraDamage;
        public readonly Trait DamageTrait;
        // The spell that has its user make the Strike. Null for any other Strike.
        public readonly SpellStrike MadeStrike;

        public StrikeAugmentation(int StatusBonus, DamagePacket ExtraDamage)
            : this(StatusBonus, ExtraDamage, null, null)
        {
        }

        public StrikeAugmentation(int StatusBonus, DamagePacket ExtraDamage, Trait DamageTrait)
            : this(StatusBonus, ExtraDamage, DamageTrait, null)
        {
        }

        public StrikeAugmentation(SpellStrike MadeStrike)
            : this(0, null, null, MadeStrike)
        {
        }

        private StrikeAugmentation(int StatusBonus, DamagePacket ExtraDamage, Trait DamageTrait, SpellStrike MadeStrike)
        {
            this.StatusBonus = StatusBonus;
            this.ExtraDamage = ExtraDamage;
            this.DamageTrait = DamageTrait;
            this.MadeStrike = MadeStrike;
        }
    }
}
