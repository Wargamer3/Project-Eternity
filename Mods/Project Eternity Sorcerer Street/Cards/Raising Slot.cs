namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A place for one part of a raised creature.
    /// </summary>
    public class RaisingSlot
    {
        public readonly RaisingPart.PartTypes PartType;
        public readonly int RequiredAge;

        public RaisingPart InstalledPart;//null while the slot is empty.

        public RaisingSlot(RaisingPart.PartTypes PartType, int RequiredAge)
        {
            this.PartType = PartType;
            this.RequiredAge = RequiredAge;
        }

        public RaisingSlot(RaisingSlot Clone)
        {
            PartType = Clone.PartType;
            RequiredAge = Clone.RequiredAge;
            InstalledPart = Clone.InstalledPart;
        }
    }
}
