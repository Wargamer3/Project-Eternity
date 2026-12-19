using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which issues of the map validation the list shows: one kind or all of them, only the floor the editor shows, and the issues whose
    // text or kind holds the typed words.
    sealed class MapIssueFilter
    {
        public bool FiltersKind;
        public MapIssue.Kinds ShownKind;
        public bool OnlyShownFloor;
        public string Search;
        public bool Typing;
        public readonly List<MapIssue> ListShownIssues;
        // The kinds the found issues have, in the order they were first found, for stepping through the kind filter.
        readonly List<MapIssue.Kinds> ListFoundKinds;

        public MapIssueFilter()
        {
            Search = string.Empty;
            ListShownIssues = new List<MapIssue>();
            ListFoundKinds = new List<MapIssue.Kinds>();
        }

        public void Refresh(List<MapIssue> ListIssues, int ShownFloor)
        {
            ListShownIssues.Clear();
            ListFoundKinds.Clear();
            foreach (MapIssue FoundIssue in ListIssues)
            {
                if (!ListFoundKinds.Contains(FoundIssue.Kind))
                {
                    ListFoundKinds.Add(FoundIssue.Kind);
                }
                if (IsShown(FoundIssue, ShownFloor))
                {
                    ListShownIssues.Add(FoundIssue);
                }
            }
        }

        bool IsShown(MapIssue Issue, int ShownFloor)
        {
            if (FiltersKind && Issue.Kind != ShownKind)
            {
                return false;
            }
            if (OnlyShownFloor && Issue.Floor != ShownFloor)
            {
                return false;
            }
            if (Search.Length == 0)
            {
                return true;
            }
            return Issue.Text.Contains(Search, StringComparison.OrdinalIgnoreCase) || MapIssue.GetKindName(Issue.Kind).Contains(Search, StringComparison.OrdinalIgnoreCase);
        }

        // Steps from all kinds through each kind the scan found and back to all kinds.
        public void ShiftKind(int Step)
        {
            if (ListFoundKinds.Count == 0)
            {
                FiltersKind = false;
                return;
            }
            int Position = -1;
            if (FiltersKind)
            {
                Position = ListFoundKinds.IndexOf(ShownKind);
            }
            int Count = ListFoundKinds.Count + 1;
            Position = ((Position + 1 + Step) % Count + Count) % Count - 1;
            FiltersKind = Position >= 0;
            if (FiltersKind)
            {
                ShownKind = ListFoundKinds[Position];
            }
        }

        public string GetKindLabel(List<MapIssue> ListIssues)
        {
            if (!FiltersKind)
            {
                return "All kinds (" + ListIssues.Count + ")";
            }
            int Count = 0;
            foreach (MapIssue FoundIssue in ListIssues)
            {
                if (FoundIssue.Kind == ShownKind)
                {
                    Count++;
                }
            }
            return MapIssue.GetKindName(ShownKind) + " (" + Count + ")";
        }

        public string GetSearchLabel()
        {
            if (Typing)
            {
                return "Find: " + Search + "_";
            }
            if (Search.Length == 0)
            {
                return "Find in issues";
            }
            return "Find: " + Search;
        }
    }
}
