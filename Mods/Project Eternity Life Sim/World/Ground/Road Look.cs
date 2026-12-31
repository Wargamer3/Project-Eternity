using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How one kind of road of a world is drawn.
    public sealed class RoadLook
    {
        public readonly GroundMaterial Material;
        // How high the earth stands between the stones of the picture, from 0 to 1. 0 for a picture that covers the whole road.
        public float EarthLevel;
        // How much grass grows between its two ruts, from 0 to 1.
        public float MiddleGrass;

        public RoadLook(GroundMaterial Material, float EarthLevel, float MiddleGrass)
        {
            this.Material = Material;
            this.EarthLevel = EarthLevel;
            this.MiddleGrass = MiddleGrass;
        }

        public RoadLook(RoadLook Source)
            : this(new GroundMaterial(Source.Material), Source.EarthLevel, Source.MiddleGrass)
        {
        }

        public RoadLook(BinaryReader BR)
        {
            Material = new GroundMaterial(BR);
            EarthLevel = BR.ReadSingle();
            MiddleGrass = BR.ReadSingle();
        }

        public void Write(BinaryWriter BW)
        {
            Material.Write(BW);
            BW.Write(EarthLevel);
            BW.Write(MiddleGrass);
        }
    }
}
