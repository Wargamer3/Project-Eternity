using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The spaces the user of a spell picked to go to later, in their order, as at the end of its next turns. The space it leaves for the first of them comes last.
    /// </summary>
    public sealed class KeptSpaces
    {
        private readonly List<FramedPoint> ListSpace;
        private bool HasLeftOriginalSpace;

        public KeptSpaces()
        {
            ListSpace = new List<FramedPoint>();
        }

        public void Add(FramedPoint KeptSpace)
        {
            ListSpace.Add(KeptSpace);
        }

        public bool HasSpace()
        {
            return ListSpace.Count > 0;
        }

        // Takes out the space the mover goes to now.
        public FramedPoint TakeNext(PlayerCharacter Mover)
        {
            if (!HasLeftOriginalSpace)
            {
                HasLeftOriginalSpace = true;
                ListSpace.Add(FramedPoint.GetPlaceOf(Mover));
            }

            FramedPoint NextSpace = ListSpace[0];
            ListSpace.RemoveAt(0);
            return NextSpace;
        }
    }
}
