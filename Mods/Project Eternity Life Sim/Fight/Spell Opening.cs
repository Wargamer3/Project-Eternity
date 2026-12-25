namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the user of a spell or an action did just before it chose it, and what that changes about the cast.
    public sealed class SpellOpening
    {
        // The last Strike it made, for a cast that follows it, as a push after a hit. Null when its last action was something else.
        public readonly StrikeContext FollowedStrike;
        // The spell it cast, for what comes right after a spell. Null when its last action was something else.
        public readonly CastableSpell FollowedCast;
        // What that spell was, once cast. Null when its last action was something else.
        public readonly CastRecord LastCastRecord;
        // The creature a spell with a range starts from instead of its user, as an animal it casts through. Null for its user.
        public readonly PlayerCharacter Conduit;
        // The rank of the slot the spell is cast from whatever it holds, and how many ranks lower than it the spell is cast. 0 for a spell cast from its own slot.
        public readonly int SpentSlotRank;
        public readonly int SpentSlotLoss;
        // The action that shapes the spell. Null for a spell cast as it is.
        public readonly CastableSpell Spellshape;
        // What changes the rank of the spell. Null for a spell cast at its own rank.
        public readonly SpellRankChange RankChange;
        // Another spell the Strikes that deliver this one deliver with it, and the actions it is cast with. Null for none.
        public readonly CastableSpell JoinedSpell;
        public readonly int JoinedActions;

        public SpellOpening(PlayerCharacter SpellUser)
        {
            FollowedStrike = SpellUser.Combat.LastStrike;
            FollowedCast = SpellUser.Combat.LastCast;
            LastCastRecord = SpellUser.Combat.LastCastRecord;
            Conduit = SpellUser.Combat.SpellConduit;
            Spellshape = SpellUser.Combat.NextSpellshape;
            RankChange = SpellUser.Combat.NextSpellRankChange;
        }

        // The same opening for a spell cast from the slot of another one.
        public SpellOpening(SpellOpening Source, int SpentSlotRank, int SpentSlotLoss)
            : this(Source, Source.Spellshape, Source.JoinedSpell, Source.JoinedActions)
        {
            this.SpentSlotRank = SpentSlotRank;
            this.SpentSlotLoss = SpentSlotLoss;
        }

        // The opening of a spell cast through an action that shapes it, as a blow that delivers it.
        public SpellOpening(SpellOpening Source, CastableSpell Spellshape, CastableSpell JoinedSpell, int JoinedActions)
        {
            FollowedStrike = Source.FollowedStrike;
            FollowedCast = Source.FollowedCast;
            LastCastRecord = Source.LastCastRecord;
            Conduit = Source.Conduit;
            this.Spellshape = Spellshape;
            this.JoinedSpell = JoinedSpell;
            this.JoinedActions = JoinedActions;
            SpentSlotRank = Source.SpentSlotRank;
            SpentSlotLoss = Source.SpentSlotLoss;
        }
    }
}
