namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The Strikes of a spell that go together (SpellStrikeGroupRules) while they are made: what they share, and the attacks to count once they are over.
    /// </summary>
    public sealed class SpellStrikeGroup
    {
        public readonly SpellStrikeGroupRules Rules;
        // Null when each Strike rolls its own damage.
        public readonly SharedDamageDice SharedDice;
        private readonly PlayerCharacter Striker;
        // The weapon thrown through the creatures. Null before the first Strike, and for a projectile that isn't a thrown weapon.
        private EncounterWeaponFlight SharedFlight;
        private EncounterStrike LastStrike;
        private int StrikeCount;

        public SpellStrikeGroup(PlayerCharacter Striker, SpellStrikeGroupRules Rules)
        {
            this.Striker = Striker;
            this.Rules = Rules;
            if (Rules.SharesDamageRoll)
            {
                SharedDice = new SharedDamageDice();
            }
        }

        // The flight a Strike with the weapon continues. Null for one with a projectile of its own.
        public EncounterWeaponFlight GetFlight(Weapon Attack, StrikeChoice Choice)
        {
            if (Rules.SharesProjectile && SharedFlight == null && WeaponThrow.IsThrow(Striker, Attack, Choice))
            {
                SharedFlight = WeaponThrow.CreateFlight(Striker, Attack);
            }

            return SharedFlight;
        }

        // Null when no weapon is on its way through the creatures.
        public Weapon GetFlyingWeapon()
        {
            if (SharedFlight == null)
            {
                return null;
            }

            return SharedFlight.Weapon;
        }

        // True for a Strike whose projectile was already shot, by an earlier Strike.
        public bool FollowsShot()
        {
            return Rules.SharesProjectile && StrikeCount > 0;
        }

        public void Count(EncounterStrike StartedStrike)
        {
            LastStrike = StartedStrike;
            StrikeCount++;
        }

        // The Strikes are all over: they count for the multiple attack penalty, and their projectile is spent.
        public void Finish()
        {
            if (StrikeCount == 0)
            {
                return;
            }

            if (Rules.CountedAttacks > 0)
            {
                Striker.Combat.StrikesThisTurn += Rules.CountedAttacks;
            }
            else
            {
                Striker.Combat.StrikesThisTurn += StrikeCount;
            }

            if (!Rules.SharesProjectile)
            {
                return;
            }

            StrikeContext LastContext = LastStrike.Context;
            if (SharedFlight != null)
            {
                Striker.Combat.CombatEncounter.LandThrownWeapon(SharedFlight, LastContext.Target, LastContext.Roll.Hit);
            }
            else
            {
                LastContext.Attack.Load.Fire(false);
            }
        }
    }
}
