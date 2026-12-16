using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Walks one battle's attacks: the first attacker, a second swing when Attack Twice applies, then the other creature's counterattack.</summary>
    public sealed class BattleAttackSequence
    {
        private readonly SorcererStreetBattleContext Battle;
        private BattleCreatureInfo Attacker;
        private BattleCreatureInfo Defender;
        private int AttacksMade;
        private bool Counterattack;

        public readonly BattleCreatureInfo FirstAttacker;
        public readonly BattleCreatureInfo SecondAttacker;

        public BattleAttackSequence(SorcererStreetBattleContext Battle)
        {
            this.Battle = Battle;
            FirstAttacker = Battle.GetCreatureInAttackOrder(0);
            SecondAttacker = Battle.GetCreatureInAttackOrder(1);
            Attacker = FirstAttacker;
            Defender = SecondAttacker;
        }

        public static bool CanAttack(BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            return Attacker.FinalHP > 0 && Defender.FinalHP > 0 && !Attacker.DisplacedFromBattle && !Defender.DisplacedFromBattle;
        }

        /// <summary>The next attack of the battle, or null when no creature attacks any more.</summary>
        public SimulatedBattleAttack GetNextAttack()
        {
            if (!CanAttack(Attacker, Defender))
            {
                return null;
            }

            if (AttacksMade > 0 && (AttacksMade == 2 || !Attacker.Creature.GetCurrentAbilities(EffectActivationPhases.Battle).AttackTwice))
            {
                if (Counterattack)
                {
                    return null;
                }

                Attacker = SecondAttacker;
                Defender = FirstAttacker;
                AttacksMade = 0;
                Counterattack = true;
            }

            AttacksMade++;
            Battle.AttackerStrikeNumber = AttacksMade;
            return new SimulatedBattleAttack(Battle, Attacker, Defender);
        }
    }
}
