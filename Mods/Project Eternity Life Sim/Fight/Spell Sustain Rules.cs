using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the user of a lasting spell decides each time it Sustains it, besides keeping it: an option of the spell, where its zone moves, which of its blocks move.
    public sealed class SpellSustainRules
    {
        // The options offered at each Sustain, as the mischief of a poltergeist. Empty for a spell that offers none.
        public readonly List<string> ListChoice;
        // The options that act on one creature its user chooses, and those that raise a barrier it places.
        public readonly List<string> ListTargetedChoice;
        public readonly List<string> ListPlacedChoice;
        // The options that become the one the spell was cast with, as another type for the damage it adds to Strikes, and those after which the spell ends.
        public readonly List<string> ListKeptChoice;
        public readonly List<string> ListEndingChoice;
        // The option the spell was cast or Sustained with last isn't offered, as a fountain that never plays the same show twice in a row.
        public bool VariesChoice;
        // The options offered replace those the spell was cast with, as one power of a mantle changed for another: it gives what the new ones give
        // (CastableSpell.ChangeOptions).
        public bool ChangesOption;
        // An option taken before isn't offered again, as a shape already used.
        public bool OffersEachOptionOnce;
        // The creature chosen, or the barrier placed, stands in the spell's zone, wherever its user is. Otherwise it is within the spell's reach from its user.
        public bool TargetsInZone;
        // How far a Sustain moves the spell's zone, in a straight line. 0 for a zone that stays.
        public int ZoneMoveFeet;
        // The zone moves as the turn of the spell user starts, without a Sustain, as a wave that rolls on.
        public bool MovesZoneEachTurn;
        // The option that moves it. Empty when every Sustain does.
        public string ZoneMoveChoice;
        // The spell user moves the zone as it casts the spell too, as terrain that rolls onto its foes at once.
        public bool MovesOnCast;
        // The moving zone acts on every creature it passes over, instead of those in it once it stopped.
        public bool ActsAlongTheWay;
        // The zone can't move past the spell's range from its user.
        public bool StaysInRange;
        // The creatures in the zone that hold this condition from the spell move with it, as those caught in shifting sand. Empty for none.
        public string CarriedCondition;
        // How many of its blocks a Sustain moves, and how far, as floating cubes of stone.
        public int MovedBlockCount;
        public int BlockMoveFeet;

        public SpellSustainRules()
        {
            ListChoice = new List<string>();
            ListTargetedChoice = new List<string>();
            ListPlacedChoice = new List<string>();
            ListKeptChoice = new List<string>();
            ListEndingChoice = new List<string>();
            CarriedCondition = string.Empty;
            ZoneMoveChoice = string.Empty;
        }

        // True when the Sustain moves the spell's zone with this option.
        public bool MovesZone(string SustainChoice)
        {
            return ZoneMoveFeet > 0 && (ZoneMoveChoice.Length == 0 || ZoneMoveChoice == SustainChoice);
        }
    }
}
