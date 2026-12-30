namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A structure the water can reflect, and how far its nearest side is from the eye, squared.
    internal sealed class MirroredStructure
    {
        internal readonly Structure Placed;
        private readonly float EyeDistance;
        private readonly bool IsCliff;

        internal MirroredStructure(Structure Placed, float EyeDistance)
        {
            this.Placed = Placed;
            this.EyeDistance = EyeDistance;
            IsCliff = CliffEdit.IsWall(Placed);
        }

        // The cliffs first, as they rise from the water and hide what stands on them, then the nearest.
        internal static int CompareOrder(MirroredStructure First, MirroredStructure Second)
        {
            if (First.IsCliff != Second.IsCliff)
            {
                return Second.IsCliff.CompareTo(First.IsCliff);
            }

            return First.EyeDistance.CompareTo(Second.EyeDistance);
        }
    }
}
