using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A ground of a world that the brush and the zones lay over its grass, such as moss, sand or lava.
    public sealed class GroundLayer
    {
        // Covers takes the place of the grass and of the earth. Stains leaves them there: its picture lightens and darkens the grass, and its tint colors the earth.
        // Grows is another grass: blades stand on it, and it takes the color painted over the grass. Height Triplanar.fx knows them by the same numbers.
        public enum Blendings { Covers, Stains, Grows }

        public string Name;
        public Blendings Blending;
        public readonly GroundMaterial Material;

        public GroundLayer(string Name, Blendings Blending, GroundMaterial Material)
        {
            this.Name = Name;
            this.Blending = Blending;
            this.Material = Material;
        }

        public GroundLayer(GroundLayer Source)
        {
            Name = Source.Name;
            Blending = Source.Blending;
            Material = new GroundMaterial(Source.Material);
        }

        public GroundLayer(BinaryReader BR)
        {
            Name = BR.ReadString();
            Blending = (Blendings)BR.ReadByte();
            Material = new GroundMaterial(BR);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write((byte)Blending);
            Material.Write(BW);
        }
    }
}
