namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The groups of one frame that drew the same way, such as every building drawn as a proxy, with their summed cost.
    sealed class RenderCostTally
    {
        public readonly string Representation;
        public int Groups;
        public long Draws;
        public long Triangles;

        public RenderCostTally(string Representation)
        {
            this.Representation = Representation;
        }

        public void Add(RenderCostGroup Group)
        {
            Groups++;
            Draws += Group.Draws;
            Triangles += Group.Triangles;
        }
    }
}
