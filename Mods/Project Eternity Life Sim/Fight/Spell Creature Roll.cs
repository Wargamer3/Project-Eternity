using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell does to one of the creatures it reaches when it isn't what it does to all of them, as metal that also poisons plants: the roll its save is read
    // from, with the damage and the conditions of every creature and its own, and the damage by type before its save.
    public sealed class SpellCreatureRoll
    {
        public readonly StrikeRoll Roll;
        public readonly Dictionary<string, int> DicDamageByType;

        public SpellCreatureRoll(StrikeRoll Roll, Dictionary<string, int> DicDamageByType)
        {
            this.Roll = Roll;
            this.DicDamageByType = DicDamageByType;
        }
    }
}
