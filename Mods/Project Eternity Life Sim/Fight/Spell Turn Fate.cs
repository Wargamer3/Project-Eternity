using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hold two fated opponents have on each other: once on each of its turns, a creature rolls its first attack or skill check against the other twice and keeps the better, or
    // has the other roll its first save against it twice and keep the worse, whichever comes first.
    public sealed class SpellTurnFate
    {
        private readonly Dictionary<PlayerCharacter, int> DicUseRoundByCreature;

        public SpellTurnFate()
        {
            DicUseRoundByCreature = new Dictionary<PlayerCharacter, int>();
        }

        // False when the creature already twisted fate this round.
        public bool Use(PlayerCharacter Creature, int Round)
        {
            int UseRound;
            if (DicUseRoundByCreature.TryGetValue(Creature, out UseRound) && UseRound == Round)
            {
                return false;
            }

            DicUseRoundByCreature[Creature] = Round;
            return true;
        }
    }
}
