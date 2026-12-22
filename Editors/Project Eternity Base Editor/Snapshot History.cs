using System;
using System.Collections.Generic;

namespace ProjectEternity.Core.Editor
{
    /// <summary>
    /// The edits made to a document since it was opened, to undo and redo them. A snapshot is the whole document as bytes, and only the part an edit changed is kept.
    /// </summary>
    public sealed class SnapshotHistory
    {
        // The largest documents, cinematic scenes, weigh about 20 MB; the oldest edits are forgotten past this size.
        private const long MaximumSize = 256 * 1024 * 1024;
        private const int UnsavedState = -1;
        private readonly List<SnapshotHistoryStep> ListUndoStep;
        private readonly List<SnapshotHistoryStep> ListRedoStep;
        private byte[] ArrayCurrentSnapshot;
        private int CurrentState;
        private int SavedState;
        private int StateCount;

        public bool CanUndo
        {
            get
            {
                return ListUndoStep.Count > 0;
            }
        }

        public bool CanRedo
        {
            get
            {
                return ListRedoStep.Count > 0;
            }
        }

        public bool IsSaved
        {
            get
            {
                return CurrentState == SavedState;
            }
        }

        public SnapshotHistory(byte[] ArrayOpenedSnapshot)
        {
            ArrayCurrentSnapshot = ArrayOpenedSnapshot;
            ListUndoStep = new List<SnapshotHistoryStep>();
            ListRedoStep = new List<SnapshotHistoryStep>();
        }

        /// <summary>
        /// Remembers what changed in the document since the last recorded edit.
        /// </summary>
        public void Record(byte[] ArrayEditedSnapshot)
        {
            if (ArrayEditedSnapshot.AsSpan().SequenceEqual(ArrayCurrentSnapshot))
            {
                return;
            }

            StateCount++;
            ListUndoStep.Add(new SnapshotHistoryStep(CurrentState, StateCount, ArrayCurrentSnapshot, ArrayEditedSnapshot));
            ListRedoStep.Clear();
            ArrayCurrentSnapshot = ArrayEditedSnapshot;
            CurrentState = StateCount;
            ForgetOldestSteps();
        }

        private void ForgetOldestSteps()
        {
            long TotalSize = 0;
            foreach (SnapshotHistoryStep UndoStep in ListUndoStep)
            {
                TotalSize += UndoStep.Size;
            }

            while (TotalSize > MaximumSize)
            {
                TotalSize -= ListUndoStep[0].Size;
                ListUndoStep.RemoveAt(0);
            }
        }

        public void MarkSaved()
        {
            SavedState = CurrentState;
        }

        /// <summary>
        /// For a document whose file holds none of the history's states.
        /// </summary>
        public void MarkUnsaved()
        {
            SavedState = UnsavedState;
        }

        /// <summary>
        /// The document as it was before the last edit.
        /// </summary>
        public byte[] Undo()
        {
            SnapshotHistoryStep UndoneStep = ListUndoStep[ListUndoStep.Count - 1];
            ListUndoStep.RemoveAt(ListUndoStep.Count - 1);
            ListRedoStep.Add(UndoneStep);
            ArrayCurrentSnapshot = UndoneStep.Undo(ArrayCurrentSnapshot);
            CurrentState = UndoneStep.StateBefore;
            return ArrayCurrentSnapshot;
        }

        /// <summary>
        /// The document as it was after the last edit undone.
        /// </summary>
        public byte[] Redo()
        {
            SnapshotHistoryStep RedoneStep = ListRedoStep[ListRedoStep.Count - 1];
            ListRedoStep.RemoveAt(ListRedoStep.Count - 1);
            ListUndoStep.Add(RedoneStep);
            ArrayCurrentSnapshot = RedoneStep.Redo(ArrayCurrentSnapshot);
            CurrentState = RedoneStep.StateAfter;
            return ArrayCurrentSnapshot;
        }
    }
}
