using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the user of a spell chose as it Sustains it. A new order chooses nothing: the spell lasts longer, and does what it does without a choice.
    // Where the zone of the spell moves is asked once the action is spent (EncounterZoneMove).
    public sealed class SustainOrder
    {
        // The option of the spell (SpellSustainRules.ListChoice). Empty for none.
        public string Choice;
        // The creature the spell acts on. Null for a spell that chooses none.
        public PlayerCharacter Target;
        // Where the barrier the option raises stands. Null for none.
        public BarrierPlacement Placement;
        public readonly List<BlockMove> ListBlockMove;

        public SustainOrder()
        {
            Choice = string.Empty;
            ListBlockMove = new List<BlockMove>();
        }
    }
}
