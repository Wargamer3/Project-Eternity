using System;
using System.Globalization;
using static ProjectEternity.Core.Operators;
using static ProjectEternity.GameScreens.SorcererStreetScreen.ActionPanelBattleAttackDamagePhase;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DamageNeutralization
    {
        public readonly AttackTypes[] ArrayNeutralizeType;
        public readonly NumberTypes SignOperator;
        public readonly string Value;
        public readonly bool OnlyOddTens;

        public DamageNeutralization(AttackTypes[] ArrayNeutralizeType, NumberTypes SignOperator, string Value)
            : this(ArrayNeutralizeType, SignOperator, Value, false)
        {
        }

        public DamageNeutralization(AttackTypes[] ArrayNeutralizeType, NumberTypes SignOperator, string Value, bool OnlyOddTens)
        {
            this.ArrayNeutralizeType = ArrayNeutralizeType;
            this.SignOperator = SignOperator;
            this.Value = Value;
            this.OnlyOddTens = OnlyOddTens;
        }

        public bool AppliesTo(CardAbilities AttackerAbilities)
        {
            foreach (AttackTypes NeutralizeType in ArrayNeutralizeType)
            {
                if (IsAttackOfType(NeutralizeType, AttackerAbilities))
                {
                    return true;
                }
            }

            return false;
        }

        public int GetNeutralizedDamage(int IncomingDamage)
        {
            if (OnlyOddTens && IncomingDamage / 10 % 2 == 0)
            {
                return 0;
            }

            double NeutralizedDamage = double.Parse(Value, CultureInfo.InvariantCulture);
            if (SignOperator == NumberTypes.Relative)
            {
                NeutralizedDamage = IncomingDamage * NeutralizedDamage / 100d;
            }

            return Math.Max(0, Math.Min(IncomingDamage, Convert.ToInt32(Math.Truncate(NeutralizedDamage))));
        }
    }
}
