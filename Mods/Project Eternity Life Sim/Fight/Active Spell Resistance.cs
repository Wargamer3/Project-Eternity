using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Resistance an active spell gives its user against each of the damage types.
    public class ActiveSpellResistance
    {
        public readonly List<string> ListDamageType;
        public readonly int Amount;

        public ActiveSpellResistance(List<string> ListDamageType, int Amount)
        {
            this.ListDamageType = ListDamageType;
            this.Amount = Amount;
        }
    }
}
