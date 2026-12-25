namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What makes the next spell of its user cost fewer actions: a cantrip, or a spell far enough below its highest spell slot.
    public sealed class SpellQuickening
    {
        public readonly int Actions;
        private readonly int RanksBelowHighest;

        public SpellQuickening(int Actions, int RanksBelowHighest)
        {
            this.Actions = Actions;
            this.RanksBelowHighest = RanksBelowHighest;
        }

        public bool Quickens(PlayerCharacter SpellUser, Spell QuickenedSpell)
        {
            if (QuickenedSpell == null || QuickenedSpell.IsAction())
            {
                return false;
            }

            if (QuickenedSpell.SpellType == Spell.SpellTypes.Cantrip)
            {
                return true;
            }

            int CastRank = new CastableSpell(SpellUser, QuickenedSpell).GetCastRank();
            return CastRank > 0 && CastRank <= SpellUser.Combat.GetHighestDailySpellSlotRank() - RanksBelowHighest;
        }
    }
}
