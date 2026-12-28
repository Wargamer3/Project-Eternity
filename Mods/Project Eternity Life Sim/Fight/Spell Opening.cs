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
        // The name of the last action it used this turn, whatever it was. Empty before its first.
        public readonly string FollowedActionName;
        // The creature a spell with a range starts from instead of its user, as an animal it casts through. Null for its user.
        public readonly PlayerCharacter Conduit;
        // The being that takes the action for its user, from where it stands. Null for an action its user takes.
        public readonly PlayerCharacter Being;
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
        // How its user knows the spell, as an innate spell or one of its class. Null for a spell it doesn't know, as one of an item.
        public readonly KnownSpell OwnSpell;

        public SpellOpening(PlayerCharacter SpellUser, Spell CastSpell)
        {
            OwnSpell = SpellUser.Spells.GetSpellToCast(CastSpell.RelativePath, SpellUser);
            FollowedStrike = SpellUser.Combat.LastStrike;
            FollowedCast = SpellUser.Combat.LastCast;
            LastCastRecord = SpellUser.Combat.LastCastRecord;
            FollowedActionName = string.Empty;
            if (SpellUser.Combat.LatestAction != null)
            {
                FollowedActionName = SpellUser.Combat.LatestAction.Name;
            }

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
            FollowedActionName = Source.FollowedActionName;
            Conduit = Source.Conduit;
            Being = Source.Being;
            this.Spellshape = Spellshape;
            this.JoinedSpell = JoinedSpell;
            this.JoinedActions = JoinedActions;
            SpentSlotRank = Source.SpentSlotRank;
            SpentSlotLoss = Source.SpentSlotLoss;
            OwnSpell = Source.OwnSpell;
        }

        // The same opening for an action a being takes.
        public SpellOpening(SpellOpening Source, PlayerCharacter Being)
            : this(Source, Source.Spellshape, Source.JoinedSpell, Source.JoinedActions)
        {
            this.Being = Being;
        }

        // The same opening for a spell its user chose to cast in another of the ways it knows it.
        public SpellOpening(SpellOpening Source, KnownSpell OwnSpell)
            : this(Source, Source.Spellshape, Source.JoinedSpell, Source.JoinedActions)
        {
            this.OwnSpell = OwnSpell;
        }
    }
}
