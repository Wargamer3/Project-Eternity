namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a creature does with its stealth in one kind of terrain it knows (WildSkills).
    public sealed class TerrainStealth
    {
        public readonly NaturalSurroundings.Terrains Terrain;
        // It can Hide and Sneak there without cover nor concealment.
        public readonly bool HidesWithoutCover;
        // A Sneak no longer than this needs no check there while no foe detects the creature, unless one is as close as the other distance. 0 when it always needs one.
        public readonly int UncheckedSneakFeet;
        public readonly int FoeDistanceFeet;

        public TerrainStealth(NaturalSurroundings.Terrains Terrain, bool HidesWithoutCover, int UncheckedSneakFeet, int FoeDistanceFeet)
        {
            this.Terrain = Terrain;
            this.HidesWithoutCover = HidesWithoutCover;
            this.UncheckedSneakFeet = UncheckedSneakFeet;
            this.FoeDistanceFeet = FoeDistanceFeet;
        }
    }
}
