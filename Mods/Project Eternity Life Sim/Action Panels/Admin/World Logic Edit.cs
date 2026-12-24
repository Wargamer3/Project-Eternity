using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One change to the world logic: its areas and graph before and after, as world.bin writes them. Switching reads the other side
    // back, so node indexes, links and settings come back exactly. Refuses when the logic no longer shows this edit's result, such as
    // after a reload of a different world.bin.
    internal sealed class WorldLogicEdit : WorldEdit
    {
        readonly WorldLogic Logic;
        byte[] ArrayBefore;
        byte[] ArrayAfter;

        internal WorldLogicEdit(string Label, WorldLogic Logic, byte[] ArrayBefore, byte[] ArrayAfter)
            : base(Label)
        {
            this.Logic = Logic;
            this.ArrayBefore = ArrayBefore;
            this.ArrayAfter = ArrayAfter;
        }

        internal override bool Switch()
        {
            if (!IsShowing(Logic, ArrayAfter))
            {
                return false;
            }
            Load(Logic, ArrayBefore);
            byte[] ArrayShown = ArrayBefore;
            ArrayBefore = ArrayAfter;
            ArrayAfter = ArrayShown;
            WorldStream.Slot.LogicNeedsSave = true;
            return true;
        }

        // Keeps the change made to the logic since ArrayBefore as one edit of the history, and reads the logic back so its event list is current.
        internal static void Commit(string Label, WorldLogic Logic, byte[] ArrayBefore, WorldEditHistory History)
        {
            byte[] ArrayAfter = Save(Logic);
            Load(Logic, ArrayAfter);
            History.Add(new WorldLogicEdit(Label, Logic, ArrayBefore, ArrayAfter));
            WorldStream.Slot.LogicNeedsSave = true;
        }

        internal static byte[] Save(WorldLogic Logic)
        {
            using (MemoryStream Stream = new MemoryStream())
            {
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    Logic.Write(BW);
                }
                return Stream.ToArray();
            }
        }

        static bool IsShowing(WorldLogic Logic, byte[] ArraySaved)
        {
            byte[] ArrayCurrent = Save(Logic);
            if (ArrayCurrent.Length != ArraySaved.Length)
            {
                return false;
            }
            for (int B = 0; B < ArrayCurrent.Length; B++)
            {
                if (ArrayCurrent[B] != ArraySaved[B])
                {
                    return false;
                }
            }
            return true;
        }

        internal static void Load(WorldLogic Logic, byte[] ArraySaved)
        {
            using (MemoryStream Stream = new MemoryStream(ArraySaved))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    Logic.Read(BR);
                }
            }

            // Whoever already stands in an area that was read back has not just entered it.
            Logic.Pause();
        }
    }
}
