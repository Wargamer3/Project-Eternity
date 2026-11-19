using System;
using static ProjectEternity.Core.Operators;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ValueModifier
    {
        public readonly SignOperators Operator;
        public readonly decimal Modifier;

        public ValueModifier(SignOperators Operator, decimal Modifier)
        {
            this.Operator = Operator;
            this.Modifier = Modifier;
        }

        public int ApplyModifier(int Value)
        {
            switch (Operator)
            {
                case SignOperators.Equal:
                    return (int)this.Modifier;

                case SignOperators.PlusEqual:
                    return Value + (int)this.Modifier;

                case SignOperators.MinusEqual:
                    return Value - (int)this.Modifier;

                case SignOperators.MultiplicatedEqual:
                    return (int)(Value * this.Modifier);

                case SignOperators.DividedEqual:
                    return (int)(Value / this.Modifier);

                case SignOperators.ModuloEqual:
                    return (int)(Value % this.Modifier);

                default:
                    throw new ArgumentOutOfRangeException(nameof(Operator));
            }
        }
    }
}
