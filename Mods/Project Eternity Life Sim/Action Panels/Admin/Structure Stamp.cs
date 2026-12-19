namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A structure a playtest used, with its fingerprint when the test last ran and whether its content differs now.
    sealed class StructureStamp
    {
        public readonly Structure House;
        public readonly long Signature;
        // The structure revision the comparison was last made at.
        public int CheckedRevision;
        public bool Changed;

        public StructureStamp(Structure House, long Signature)
        {
            this.House = House;
            this.Signature = Signature;
            CheckedRevision = House.Revision;
        }

        // Compares the structure with the fingerprint again when its revision moved. Pieces are only released once saved and
        // compared, so an unloaded structure keeps its last answer.
        public void Compare()
        {
            if (!House.Alive)
            {
                Changed = true;
                return;
            }
            if (House.Revision == CheckedRevision || !House.PiecesLoaded)
            {
                return;
            }
            CheckedRevision = House.Revision;
            Changed = StructureSignature.Of(House) != Signature;
        }
    }
}
