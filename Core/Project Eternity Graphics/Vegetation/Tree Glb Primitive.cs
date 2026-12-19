namespace ProjectEternity.Core.Graphics
{
    // The accessors and material of one primitive a TreeGlbWriter lists.
    public sealed class TreeGlbPrimitive
    {
        public readonly int Positions;
        public readonly int Normals;
        public readonly int Texcoords;
        public readonly int Wind;
        public readonly int Indices;
        public readonly int Material;

        public TreeGlbPrimitive(int Positions, int Normals, int Texcoords, int Wind, int Indices, int Material)
        {
            this.Positions = Positions;
            this.Normals = Normals;
            this.Texcoords = Texcoords;
            this.Wind = Wind;
            this.Indices = Indices;
            this.Material = Material;
        }
    }
}
