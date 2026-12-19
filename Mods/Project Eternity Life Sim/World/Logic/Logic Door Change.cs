namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A door that opened or closed during a frame, kept until the logic fires Door opened or Door closed on the next one.
    public sealed class LogicDoorChange
    {
        public readonly PlayerCharacter Person;
        public readonly MapInfo Chunk;
        public readonly FurnitureItem Leaf;
        public readonly FurnitureItem OtherLeaf;
        public readonly bool Open;

        public LogicDoorChange(PlayerCharacter Person, MapInfo Chunk, FurnitureItem Leaf, FurnitureItem OtherLeaf, bool Open)
        {
            this.Person = Person;
            this.Chunk = Chunk;
            this.Leaf = Leaf;
            this.OtherLeaf = OtherLeaf;
            this.Open = Open;
        }
    }
}
