namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Temporary Hit Points the spell user gains on a degree of the save or of the spell attack: rolled dice, or as many as the Hit Points the target lost to the spell,
    // conditions such as drained included. They last until the start of the spell user's next turn, or until spent.
    public sealed class SpellUserTemporaryHitPointsGrant
    {
        public readonly string When;
        public readonly DamagePacket Amount;
        public readonly bool FromHitPointsLost;
        // The Hit Points lost are divided by it, rounded down: 2 for half of them.
        public readonly int LostHitPointsDivisor;
        public readonly bool ExpiresAtTurnStart;
        // The spell user gains them only when the spell kills the target, as a devoured life.
        public readonly bool OnlyWhenTargetDies;

        public SpellUserTemporaryHitPointsGrant(string When, DamagePacket Amount, bool FromHitPointsLost, int LostHitPointsDivisor, bool ExpiresAtTurnStart, bool OnlyWhenTargetDies)
        {
            this.LostHitPointsDivisor = LostHitPointsDivisor;
            this.OnlyWhenTargetDies = OnlyWhenTargetDies;
            this.When = When;
            this.Amount = Amount;
            this.FromHitPointsLost = FromHitPointsLost;
            this.ExpiresAtTurnStart = ExpiresAtTurnStart;
        }
    }
}
