using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// What holds two points of a cloth together. Most of them are the bone that goes from a joint to the next one; the extra ones of a net only keep it in shape.
    /// </summary>
    public sealed class StageClothLink
    {
        public readonly int StartIndex;
        public readonly int EndIndex;
        public readonly bool IsExtra;
        // Nothing keeps it from getting longer.
        public readonly bool IsFree;
        // The obstacles of the whole net stop it.
        public readonly bool StopsAtObstacles;
        // It tells how the joints at its ends turn around themselves.
        public readonly bool IsWide;
        // The joint of its start looks at its end.
        public readonly bool TurnsJoint;
        public readonly float Thickness;
        // Without a length of its own, it has the one the character gives it when the calculation starts.
        private readonly bool HasLength;
        public float Length;

        public StageClothLink(JsonNode Settings)
        {
            JsonArray ListEnd = Settings["Ends"].AsArray();
            StartIndex = ListEnd[0].GetValue<int>();
            EndIndex = ListEnd[1].GetValue<int>();
            IsExtra = Settings["IsExtra"] != null;
            IsFree = Settings["IsFree"] != null;
            StopsAtObstacles = Settings["StopsAtObstacles"] != null;
            IsWide = Settings["IsWide"] != null;
            TurnsJoint = Settings["TurnsJoint"] != null;
            Thickness = StageClothesSettings.GetNumber(Settings, "Thickness");
            HasLength = Settings["Length"] != null;
            Length = StageClothesSettings.GetNumber(Settings, "Length");
        }

        public void Start(float StartLength)
        {
            if (!HasLength)
            {
                Length = StartLength;
            }
        }
    }
}
