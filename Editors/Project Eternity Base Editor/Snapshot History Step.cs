using System;

namespace ProjectEternity.Core.Editor
{
    /// <summary>
    /// The part of a snapshot one edit changed, before and after it.
    /// </summary>
    public sealed class SnapshotHistoryStep
    {
        public readonly int StateBefore;
        public readonly int StateAfter;
        private readonly int Start;
        private readonly byte[] ArrayByteBefore;
        private readonly byte[] ArrayByteAfter;

        public int Size
        {
            get
            {
                return ArrayByteBefore.Length + ArrayByteAfter.Length;
            }
        }

        public SnapshotHistoryStep(int StateBefore, int StateAfter, byte[] ArraySnapshotBefore, byte[] ArraySnapshotAfter)
        {
            this.StateBefore = StateBefore;
            this.StateAfter = StateAfter;
            int ShortestLength = Math.Min(ArraySnapshotBefore.Length, ArraySnapshotAfter.Length);
            while (Start < ShortestLength && ArraySnapshotBefore[Start] == ArraySnapshotAfter[Start])
            {
                Start++;
            }

            int EndLength = 0;
            while (EndLength < ShortestLength - Start && ArraySnapshotBefore[ArraySnapshotBefore.Length - 1 - EndLength] == ArraySnapshotAfter[ArraySnapshotAfter.Length - 1 - EndLength])
            {
                EndLength++;
            }

            ArrayByteBefore = new byte[ArraySnapshotBefore.Length - Start - EndLength];
            Array.Copy(ArraySnapshotBefore, Start, ArrayByteBefore, 0, ArrayByteBefore.Length);
            ArrayByteAfter = new byte[ArraySnapshotAfter.Length - Start - EndLength];
            Array.Copy(ArraySnapshotAfter, Start, ArrayByteAfter, 0, ArrayByteAfter.Length);
        }

        public byte[] Undo(byte[] ArraySnapshotAfter)
        {
            return ReplaceBytes(ArraySnapshotAfter, ArrayByteAfter.Length, ArrayByteBefore);
        }

        public byte[] Redo(byte[] ArraySnapshotBefore)
        {
            return ReplaceBytes(ArraySnapshotBefore, ArrayByteBefore.Length, ArrayByteAfter);
        }

        private byte[] ReplaceBytes(byte[] ArraySnapshot, int ReplacedLength, byte[] ArrayNewByte)
        {
            byte[] ArrayResult = new byte[ArraySnapshot.Length - ReplacedLength + ArrayNewByte.Length];
            Array.Copy(ArraySnapshot, 0, ArrayResult, 0, Start);
            Array.Copy(ArrayNewByte, 0, ArrayResult, Start, ArrayNewByte.Length);
            int EndStart = Start + ReplacedLength;
            Array.Copy(ArraySnapshot, EndStart, ArrayResult, Start + ArrayNewByte.Length, ArraySnapshot.Length - EndStart);
            return ArrayResult;
        }
    }
}
