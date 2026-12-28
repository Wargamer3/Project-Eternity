namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell whose magic feeds others: the rounds of the spells that help its user or its allies don't pass while one they affect is near.
    public sealed class SpellDurationKeeping
    {
        private readonly int RangeFeet;
        private readonly int LeastRounds;

        public SpellDurationKeeping(int RangeFeet, int LeastRounds)
        {
            this.RangeFeet = RangeFeet;
            this.LeastRounds = LeastRounds;
        }

        // True when the spell that feeds others does it for this one now.
        public bool Keeps(ActiveSpell FeedingSpell, ActiveSpell PassingSpell)
        {
            PlayerCharacter Feeder = FeedingSpell.SourceCastableSpell.GetPerformer();
            Skirmish Fight = FeedingSpell.SpellUser.Combat.CombatEncounter.Fight;
            bool IsLongSpell = PassingSpell.SourceCastableSpell.GetDurationRounds() >= LeastRounds && !PassingSpell.CastSpell.IsAction();
            if (!IsLongSpell || PassingSpell.Being != null || Fight.Relations.IsHostile(FeedingSpell.SpellUser, PassingSpell.SpellUser))
            {
                return false;
            }

            foreach (PlayerCharacter AffectedCreature in PassingSpell.ListAffected)
            {
                bool IsFriend = AffectedCreature == FeedingSpell.SpellUser || Fight.Relations.IsAlly(FeedingSpell.SpellUser, AffectedCreature);
                if (IsFriend && OverworldEncounter.IsWithinRange(Feeder, AffectedCreature, RangeFeet))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
