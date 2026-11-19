using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Walks one battle's attacks: the first attacker, a second swing when Attack Twice applies, then the other creature's counterattack.</summary>
    internal sealed class BattleAttackSequence
    {
        private BattleCreatureInfo Attacker;
        private BattleCreatureInfo Defender;
        private int AttacksMade;
        private bool Counterattack;

        internal readonly BattleCreatureInfo FirstAttacker;
        internal readonly BattleCreatureInfo SecondAttacker;

        internal BattleAttackSequence(SorcererStreetBattleContext Battle)
        {
            FirstAttacker = Battle.GetCreatureInInitialAttackOrder(0);
            SecondAttacker = Battle.GetCreatureInInitialAttackOrder(1);
            Attacker = FirstAttacker;
            Defender = SecondAttacker;
        }

        internal bool TryGetNextAttack(out BattleCreatureInfo AttackingCreature, out BattleCreatureInfo DefendingCreature)
        {
            AttackingCreature = null;
            DefendingCreature = null;
            if (!BattleAttackRules.CanAttack(Attacker, Defender))
            {
                return false;
            }

            if (AttacksMade > 0 && (AttacksMade == 2 || !Attacker.Creature.GetCurrentAbilities(EffectActivationPhases.Battle).AttackTwice))
            {
                if (Counterattack)
                {
                    return false;
                }

                Attacker = SecondAttacker;
                Defender = FirstAttacker;
                AttacksMade = 0;
                Counterattack = true;
            }

            AttacksMade++;
            AttackingCreature = Attacker;
            DefendingCreature = Defender;
            return true;
        }
    }
}
