using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Strikes the section of a spell's barrier the AI chose to break, as the wall that keeps it from its target.
    /// </summary>
    public sealed class CombatBarrierStrikeStep : CombatTurnStep
    {
        private readonly BarrierSectionTarget Target;
        private readonly Weapon StrikeWeapon;

        public CombatBarrierStrikeStep(PlayerCharacter Owner, OverworldEncounter Encounter, BarrierSectionTarget Target, Weapon StrikeWeapon)
            : base("BarrierStrike", Owner, Encounter)
        {
            this.Target = Target;
            this.StrikeWeapon = StrikeWeapon;
        }

        protected override bool UseTurnAction()
        {
            if (BarrierStrike.GetStrikeError(Encounter.Fight, Owner, Target, StrikeWeapon, 1).Length > 0)
            {
                return false;
            }

            BarrierStrike.Strike(Encounter.Fight, Owner, Target, StrikeWeapon, RandomHelper.Next(20) + 1, 1);
            return true;
        }

        protected override AutomatedAction Copy()
        {
            return new CombatBarrierStrikeStep(Owner, Encounter, Target, StrikeWeapon);
        }
    }
}
