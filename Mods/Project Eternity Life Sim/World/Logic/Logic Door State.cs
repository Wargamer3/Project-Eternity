namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A door leaf as it was before a test run first swung, locked or unlocked it.
    public sealed class LogicDoorState
    {
        public readonly MapInfo Chunk;
        public readonly FurnitureItem Leaf;
        public readonly bool Open;
        public readonly bool Locked;

        public LogicDoorState(MapInfo Chunk, FurnitureItem Leaf)
        {
            this.Chunk = Chunk;
            this.Leaf = Leaf;
            Open = Leaf.Open;
            Locked = Leaf.Locked;
        }
    }
}
