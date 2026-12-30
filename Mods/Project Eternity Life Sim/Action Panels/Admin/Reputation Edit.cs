using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One change to the reputation groups and their points, before and after, as the town book writes them. Refuses when the points no longer show this
    // edit's result, such as after a favor done in play.
    sealed class ReputationEdit : WorldEdit
    {
        readonly TownBook Book;
        byte[] ArrayBefore;
        byte[] ArrayAfter;

        // Keeps the reputations as they are; change them, call Finish, then add the edit to the history.
        internal ReputationEdit(string Label)
            : base(Label)
        {
            Book = TownLife.Book;
            ArrayBefore = Save();
            ArrayAfter = ArrayBefore;
        }

        internal void Finish()
        {
            ArrayAfter = Save();
            Book.Reputations.Revision++;
            WorldStream.Slot.LogicNeedsSave = true;
        }

        internal override bool Switch()
        {
            if (Book != TownLife.Book || !IsShowingResult())
            {
                return false;
            }

            using (MemoryStream Stream = new MemoryStream(ArrayBefore))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    Book.Reputations.Read(BR);
                }
            }

            byte[] ArrayShown = ArrayBefore;
            ArrayBefore = ArrayAfter;
            ArrayAfter = ArrayShown;
            WorldStream.Slot.LogicNeedsSave = true;
            return true;
        }

        bool IsShowingResult()
        {
            byte[] ArrayCurrent = Save();
            if (ArrayCurrent.Length != ArrayAfter.Length)
            {
                return false;
            }

            for (int B = 0; B < ArrayCurrent.Length; B++)
            {
                if (ArrayCurrent[B] != ArrayAfter[B])
                {
                    return false;
                }
            }

            return true;
        }

        byte[] Save()
        {
            using (MemoryStream Stream = new MemoryStream())
            {
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    Book.Reputations.Write(BW);
                }

                return Stream.ToArray();
            }
        }
    }
}
