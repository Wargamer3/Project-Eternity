using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A spring between the points of two strands of the same group.
    /// </summary>
    public sealed class StageClothSpring
    {
        private readonly StageClothStrand FirstStrand;
        private readonly int FirstPointIndex;
        private readonly StageClothStrand SecondStrand;
        private readonly int SecondPointIndex;
        private readonly float Length;
        private readonly float Strength;

        public StageClothSpring(JsonNode Settings, StageClothStrand[] ArrayStrand)
        {
            FirstStrand = ArrayStrand[StageClothesSettings.GetWhole(Settings, "Strand")];
            FirstPointIndex = StageClothesSettings.GetWhole(Settings, "Point");
            SecondStrand = ArrayStrand[StageClothesSettings.GetWhole(Settings, "OtherStrand")];
            SecondPointIndex = StageClothesSettings.GetWhole(Settings, "OtherPoint");
            Length = StageClothesSettings.GetNumber(Settings, "Length");
            Strength = StageClothesSettings.GetNumber(Settings, "Strength");
        }

        public void Pull()
        {
            System.Numerics.Vector3 Push = StageClothStrand.GetSpringPush(SecondStrand.GetFormerPlace(SecondPointIndex) - FirstStrand.GetFormerPlace(FirstPointIndex), Length, Strength);
            FirstStrand.AddPush(FirstPointIndex, -Push);
            SecondStrand.AddPush(SecondPointIndex, Push);
        }
    }
}
