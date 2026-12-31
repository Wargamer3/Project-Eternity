using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One change to the grounds, the waters or the roads of the world, kept as world.bin writes them before and after it.
    internal sealed class GroundLooksEdit : WorldEdit
    {
        private readonly WorldSlot Slot;
        private byte[] ArrayWaiting;

        // Before is what TakeLooks returned before the change, which is already done.
        public GroundLooksEdit(string Label, byte[] Before)
            : base(Label)
        {
            Slot = WorldStream.Slot;
            ArrayWaiting = Before;
            Slot.LooksNeedSave = true;
        }

        public static byte[] TakeLooks(WorldSlot Slot)
        {
            using (MemoryStream Looks = new MemoryStream())
            using (BinaryWriter BW = new BinaryWriter(Looks))
            {
                Slot.Grounds.Write(BW);
                Slot.Waters.Write(BW);
                Slot.Roads.Write(BW);
                BW.Flush();
                return Looks.ToArray();
            }
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }

            byte[] ArrayReplaced = TakeLooks(Slot);
            using (BinaryReader BR = new BinaryReader(new MemoryStream(ArrayWaiting)))
            {
                Slot.Grounds.Read(BR);
                Slot.Waters.Read(BR);
                Slot.Roads.Read(BR);
            }

            ArrayWaiting = ArrayReplaced;
            Slot.LooksNeedSave = true;
            return true;
        }
    }
}
