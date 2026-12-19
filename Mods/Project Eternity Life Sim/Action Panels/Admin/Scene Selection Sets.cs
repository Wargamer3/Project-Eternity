using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The selection sets the player named in this session, the dialog that lists them, and the set being renamed. The sets belong
    // to the loaded save; loading another one starts with none.
    sealed class SceneSelectionSets
    {
        public const int NameLength = 40;

        public readonly List<SceneSelectionSet> ListSets;
        public bool Open;
        // The set the player last clicked, which Add, Remove, Rename and Delete act on, or -1.
        public int ChosenIndex = -1;
        // The set whose name is being typed, or -1.
        public int RenamedIndex = -1;
        public string PendingName = string.Empty;
        public bool ReplaceName;
        public int FirstRow;
        WorldSlot SetsSlot;
        int CreatedCount;

        public SceneSelectionSets()
        {
            ListSets = new List<SceneSelectionSet>();
        }

        public bool IsRenaming()
        {
            return RenamedIndex >= 0;
        }

        // Starts over when another save was loaded, and forgets pieces that are gone.
        public void Refresh()
        {
            if (SetsSlot != WorldStream.Slot)
            {
                SetsSlot = WorldStream.Slot;
                ListSets.Clear();
                CreatedCount = 0;
                RenamedIndex = -1;
                ChosenIndex = -1;
            }
            foreach (SceneSelectionSet ActiveSet in ListSets)
            {
                ActiveSet.RemoveMissing();
            }
        }

        // Names the selection as a new set and starts renaming it, so the player can type over the default name.
        public string SaveSelection(SceneGroup Group)
        {
            CreatedCount++;
            SceneSelectionSet NewSet = new SceneSelectionSet("Set " + CreatedCount);
            NewSet.Add(Group);
            ListSets.Add(NewSet);
            ChosenIndex = ListSets.Count - 1;
            FirstRow = ListSets.Count;
            BeginRename(ChosenIndex);
            return "Saved " + NewSet.DicChunkByPiece.Count + " pieces as " + NewSet.Name + ". Type a name and press Enter, or Esc to keep it.";
        }

        public void BeginRename(int SetIndex)
        {
            RenamedIndex = SetIndex;
            PendingName = ListSets[SetIndex].Name;
            ReplaceName = true;
        }

        public string ApplyRename()
        {
            string Name = PendingName.Trim();
            SceneSelectionSet RenamedSet = ListSets[RenamedIndex];
            RenamedIndex = -1;
            if (Name.Length == 0)
            {
                return "Kept the name " + RenamedSet.Name + ".";
            }
            RenamedSet.Name = Name;
            return "Renamed the set to " + Name + ".";
        }

        public void CancelRename()
        {
            RenamedIndex = -1;
        }

        // Selects the set's pieces, or adds them to the selection. Returns the message to show.
        public string SelectSet(int SetIndex, SceneGroup Group, SceneVisibility Visibility, bool Extend)
        {
            ChosenIndex = SetIndex;
            SceneSelectionSet ChosenSet = ListSets[SetIndex];
            int Forgotten = ChosenSet.RemoveMissing();
            if (!Extend)
            {
                Group.Clear();
            }
            int Locked = 0;
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in ChosenSet.DicChunkByPiece)
            {
                if (Visibility.IsLocked(Entry.Key))
                {
                    Locked++;
                    continue;
                }
                Group.Add(Entry.Key, Entry.Value);
            }
            string Result = "Selected " + ChosenSet.Name + " (" + (ChosenSet.DicChunkByPiece.Count - Locked) + " pieces).";
            if (Locked > 0)
            {
                Result += " " + Locked + " locked pieces were left out.";
            }
            if (Forgotten > 0)
            {
                Result += " " + Forgotten + " pieces were deleted or unloaded and left the set.";
            }
            return Result;
        }

        public string AddSelection(int SetIndex, SceneGroup Group)
        {
            SceneSelectionSet ChosenSet = ListSets[SetIndex];
            ChosenSet.Add(Group);
            return ChosenSet.Name + " now holds " + ChosenSet.DicChunkByPiece.Count + " pieces.";
        }

        public string RemoveSelection(int SetIndex, SceneGroup Group)
        {
            SceneSelectionSet ChosenSet = ListSets[SetIndex];
            ChosenSet.Remove(Group);
            return ChosenSet.Name + " now holds " + ChosenSet.DicChunkByPiece.Count + " pieces.";
        }

        public string DeleteSet(int SetIndex)
        {
            string Name = ListSets[SetIndex].Name;
            ListSets.RemoveAt(SetIndex);
            RenamedIndex = -1;
            ChosenIndex = -1;
            return "Deleted the set " + Name + ". Its pieces are untouched.";
        }

        public string GetRowLabel(int SetIndex)
        {
            SceneSelectionSet ShownSet = ListSets[SetIndex];
            string Name = ShownSet.Name;
            if (SetIndex == RenamedIndex)
            {
                Name = PendingName + "|";
            }
            return Name + "  (" + ShownSet.DicChunkByPiece.Count + ")";
        }
    }
}
