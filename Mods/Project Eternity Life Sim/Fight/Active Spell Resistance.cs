using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Resistance an active spell gives its user against each of the damage types.
    public class ActiveSpellResistance
    {
        public readonly List<string> ListDamageType;
        public readonly int Amount;
        // The types and the traits of damage it doesn't count against, separated by |, as Force|Ghost Touch.
        public readonly string Exceptions;
        // It counts twice against damage that isn't magical, as that of a body of shadow.
        public readonly bool DoubledAgainstNonmagical;

        public ActiveSpellResistance(List<string> ListDamageType, int Amount)
            : this(ListDamageType, Amount, string.Empty, false)
        {
        }

        public ActiveSpellResistance(List<string> ListDamageType, int Amount, string Exceptions, bool DoubledAgainstNonmagical)
        {
            this.ListDamageType = ListDamageType;
            this.Amount = Amount;
            this.Exceptions = Exceptions;
            this.DoubledAgainstNonmagical = DoubledAgainstNonmagical;
        }
    }
}
