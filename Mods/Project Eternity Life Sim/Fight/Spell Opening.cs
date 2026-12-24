namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the user of a spell or an action did just before it chose it, and what that changes about the cast.
    public sealed class SpellOpening
    {
        // The last Strike it made, for a cast that follows it, as a push after a hit. Null when its last action was something else.
        public readonly StrikeContext FollowedStrike;
        // The spell it cast, for what comes right after a spell. Null when its last action was something else.
        public readonly CastableSpell FollowedCast;
        // The creature a spell with a range starts from instead of its user, as an animal it casts through. Null for its user.
        public readonly PlayerCharacter Conduit;

        public SpellOpening(PlayerCharacter SpellUser)
        {
            FollowedStrike = SpellUser.Combat.LastStrike;
            FollowedCast = SpellUser.Combat.LastCast;
            Conduit = SpellUser.Combat.SpellConduit;
        }
    }
}
