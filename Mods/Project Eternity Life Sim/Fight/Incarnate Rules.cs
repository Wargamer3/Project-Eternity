using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The being a spell calls for a moment: its look, its size, how it moves, and the actions it takes as it arrives and as it departs, at the rank of the spell.
    public sealed class IncarnateRules
    {
        public readonly string BeingName;
        // The bestiary creature it looks like. Empty for a being nobody sees.
        public readonly string LikenessPath;
        public readonly CharacterAncestry.CharacterSizes Size;
        // 0 for a being that stays where it arrived.
        public readonly int SpeedFeet;
        public readonly bool Flies;
        public readonly List<string> ListArrivalPath;
        public readonly List<string> ListDeparturePath;
        // It comes back to the spell user as it departs: its last actions start from there.
        public readonly bool ReturnsToSpellUser;
        // It runs along the lines of its last actions, as a herd over those in its way.
        public readonly bool RunsAlongLines;
        // How many bodies it is made of, as an army that fights as one, and their size. 1 for a single body, of the size of the being.
        public readonly int BodyCount;
        public readonly CharacterAncestry.CharacterSizes BodySize;
        // It stands in the spaces of others, as a swarm.
        public bool SharesSpaces;

        public IncarnateRules(string BeingName, string LikenessPath, CharacterAncestry.CharacterSizes Size, int SpeedFeet, bool Flies, bool ReturnsToSpellUser,
            bool RunsAlongLines, int BodyCount, CharacterAncestry.CharacterSizes BodySize)
        {
            this.BodyCount = BodyCount;
            this.BodySize = BodySize;
            this.RunsAlongLines = RunsAlongLines;
            this.BeingName = BeingName;
            this.LikenessPath = LikenessPath;
            this.Size = Size;
            this.SpeedFeet = SpeedFeet;
            this.Flies = Flies;
            this.ReturnsToSpellUser = ReturnsToSpellUser;
            ListArrivalPath = new List<string>();
            ListDeparturePath = new List<string>();
        }

        // The body of the being, as a creature of the bestiary. Nothing touches it: what it can take doesn't count.
        public BestiaryEntry CreateEntry(int Level)
        {
            BestiaryEntry Entry = new BestiaryEntry();
            Entry.Name = BeingName;
            Entry.Level = Level;
            Entry.HitPoints = 1;
            Entry.SpeedFeet = SpeedFeet;
            if (LikenessPath.Length > 0)
            {
                Entry.ModelPath = new BestiaryEntry(LikenessPath).ModelPath;
            }

            Entry.Size = Size;
            return Entry;
        }
    }
}
