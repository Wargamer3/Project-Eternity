namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One test of BuildCharaSpecialParts' switch on the dungeon: with at least MinimumPartySize members who have joined, a roll (0 to 99)
    /// from MinimumRoll up to and without MaximumRoll, and a floor, counted from 1, of MinimumFloor or more, one cell takes the part only
    /// Character passes (DungeonFloorLayout.SetCharacterParts). The tests are tried in order until one finds a cell for its part.
    /// </summary>
    public class DungeonCharacterPartRule
    {
        public readonly int MinimumPartySize;
        public readonly int MinimumRoll;
        public readonly int MaximumRoll;
        public readonly int MinimumFloor;

        /// <summary>
        /// The character, numbered as the party (Toan 0 to Osmond 5), whose part the cell takes.
        /// </summary>
        public readonly int Character;

        public DungeonCharacterPartRule(int MinimumPartySize, int MinimumRoll, int MaximumRoll, int MinimumFloor, int Character)
        {
            this.MinimumPartySize = MinimumPartySize;
            this.MinimumRoll = MinimumRoll;
            this.MaximumRoll = MaximumRoll;
            this.MinimumFloor = MinimumFloor;
            this.Character = Character;
        }

        public bool IsMet(int PartySize, int Roll, int FloorNumber)
        {
            return PartySize >= MinimumPartySize && Roll >= MinimumRoll && Roll < MaximumRoll && FloorNumber >= MinimumFloor;
        }
    }
}
