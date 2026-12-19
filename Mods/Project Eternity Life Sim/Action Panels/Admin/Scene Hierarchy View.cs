using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class SceneHierarchyView
    {
        internal readonly string Search;
        internal readonly int First;
        readonly HashSet<string> OpenBranches;
        readonly HashSet<string> ClosedSearchBranches;

        internal SceneHierarchyView(string Search, int First, HashSet<string> OpenBranches, HashSet<string> ClosedSearchBranches)
        {
            this.Search = Search;
            this.First = First;
            this.OpenBranches = new HashSet<string>(OpenBranches);
            this.ClosedSearchBranches = new HashSet<string>(ClosedSearchBranches);
        }

        internal bool Shows(string Filter, int FirstRow, HashSet<string> Open, HashSet<string> Closed)
        {
            if (Search != Filter || First != FirstRow)
            {
                return false;
            }
            if (string.IsNullOrWhiteSpace(Filter))
            {
                return OpenBranches.SetEquals(Open);
            }
            return ClosedSearchBranches.SetEquals(Closed);
        }

        internal void RestoreBranches(HashSet<string> Open, HashSet<string> Closed)
        {
            Open.Clear();
            Open.UnionWith(OpenBranches);
            Closed.Clear();
            Closed.UnionWith(ClosedSearchBranches);
        }
    }
}
