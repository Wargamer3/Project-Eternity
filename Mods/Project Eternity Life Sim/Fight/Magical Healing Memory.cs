namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that magic healed remembers it for a day, by the tradition of that magic, for the healers who do better without it.
    public static class MagicalHealingMemory
    {
        private const double HoursPerDay = 24d;
        private const string MemoryName = "Healed by magic";

        public static void Note(PlayerCharacter HealedCreature, HealingSource Source)
        {
            Spell HealingSpell = Source.SourceSpell.CastSpell;
            if (HealingSpell.IsAction() && !Source.HasOneTrait("Magical"))
            {
                return;
            }

            HealedCreature.Combat.SetTemporaryImmunity(GetKey(string.Empty), HoursPerDay);
            string Tradition = Source.SourceSpell.SourceCastableSpell.GetTradition();
            if (Tradition.Length > 0)
            {
                HealedCreature.Combat.SetTemporaryImmunity(GetKey(Tradition), HoursPerDay);
            }
        }

        // Tradition: Divine for one. Empty for any magic.
        public static bool WasHealed(PlayerCharacter Creature, string Tradition)
        {
            return Creature.Combat.HasTemporaryImmunity(GetKey(Tradition));
        }

        private static string GetKey(string Tradition)
        {
            return MemoryName + ":" + Tradition;
        }
    }
}
