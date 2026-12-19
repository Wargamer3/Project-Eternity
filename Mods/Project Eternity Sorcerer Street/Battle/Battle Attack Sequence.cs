using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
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

        public SimulatedBattleAttack GetNextAttack()
        {
            if (!CanAttack(Attacker, Defender))
            {
                return null;
            }

            while (HasAttackerFinished())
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

        private bool HasAttackerFinished()
        {
            if (AttacksMade == 0)
            {
                return IsBattleParalyzed(Attacker);
            }

            return AttacksMade == 2 || !Attacker.Creature.GetCurrentAbilities(EffectActivationPhases.Battle).AttackTwice;
        }
    }
}
