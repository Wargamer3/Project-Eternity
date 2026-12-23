using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lines a spell draws one at a time, as a constellation: each starts at the spell user or at an anchor a line already reaches, and ends at another creature or
    // object. A line whose anchors come to stand too far apart breaks, and so do the lines nothing connects to the spell user anymore.
    public sealed class SpellAnchorLines
    {
        private const float DistanceToleranceFeet = .5f;

        private readonly PlayerCharacter SpellUser;
        // The longest a line can be.
        public readonly int LineFeet;
        public readonly List<SpellAnchorLine> ListLine;

        public SpellAnchorLines(PlayerCharacter SpellUser, int LineFeet)
        {
            this.SpellUser = SpellUser;
            this.LineFeet = LineFeet;
            ListLine = new List<SpellAnchorLine>();
        }

        public SpellAnchorLines(SpellAnchorLines SourceLines)
            : this(SourceLines.SpellUser, SourceLines.LineFeet)
        {
            ListLine.AddRange(SourceLines.ListLine);
        }

        // Where another line can start: the spell user, then the end of each line.
        public List<SpellAnchor> GetAnchors()
        {
            List<SpellAnchor> ListAnchor = new List<SpellAnchor>();
            ListAnchor.Add(new SpellAnchor(SpellUser));
            foreach (SpellAnchorLine DrawnLine in ListLine)
            {
                if (!HasAnchor(ListAnchor, DrawnLine.End))
                {
                    ListAnchor.Add(DrawnLine.End);
                }
            }

            return ListAnchor;
        }

        private static bool HasAnchor(List<SpellAnchor> ListAnchor, SpellAnchor SearchedAnchor)
        {
            foreach (SpellAnchor ListedAnchor in ListAnchor)
            {
                if (ListedAnchor.IsSameAs(SearchedAnchor))
                {
                    return true;
                }
            }

            return false;
        }

        // True when the creature is one of the anchors, the spell user included: the lines don't act on it.
        public bool HasAnchor(PlayerCharacter Creature)
        {
            return HasAnchor(GetAnchors(), new SpellAnchor(Creature));
        }

        // Why the line can't be drawn after the others. Empty when it can.
        public string GetLineError(SpellAnchorLine DrawnLine)
        {
            if (DrawnLine.Start.IsSameAs(DrawnLine.End))
            {
                return "Choose another creature or object.";
            }

            foreach (SpellAnchorLine EarlierLine in ListLine)
            {
                if (EarlierLine.Joins(DrawnLine.Start, DrawnLine.End))
                {
                    return "These two are already connected.";
                }
            }

            if (IsTooLong(DrawnLine))
            {
                return "Choose a creature or an object within " + LineFeet + " feet of " + DrawnLine.Start.GetName() + ".";
            }

            return string.Empty;
        }

        private bool IsTooLong(SpellAnchorLine DrawnLine)
        {
            return DrawnLine.GetGapUnits() > PracticeMath.ToUnits(LineFeet + DistanceToleranceFeet);
        }

        // Drops the lines whose anchors stand too far apart, then those without a path back to the spell user. Returns how many broke.
        public int BreakLines()
        {
            int LineCount = ListLine.Count;
            for (int L = ListLine.Count - 1; L >= 0; L--)
            {
                if (IsTooLong(ListLine[L]))
                {
                    ListLine.RemoveAt(L);
                }
            }

            if (ListLine.Count < LineCount)
            {
                DropUnconnectedLines();
            }

            return LineCount - ListLine.Count;
        }

        private void DropUnconnectedLines()
        {
            List<SpellAnchor> ListReachedAnchor = new List<SpellAnchor>();
            ListReachedAnchor.Add(new SpellAnchor(SpellUser));
            List<SpellAnchorLine> ListUnreachedLine = new List<SpellAnchorLine>(ListLine);
            bool HasReachedLine = true;
            while (HasReachedLine)
            {
                HasReachedLine = false;
                for (int L = ListUnreachedLine.Count - 1; L >= 0; L--)
                {
                    SpellAnchorLine UnreachedLine = ListUnreachedLine[L];
                    if (HasAnchor(ListReachedAnchor, UnreachedLine.Start) || HasAnchor(ListReachedAnchor, UnreachedLine.End))
                    {
                        ListReachedAnchor.Add(UnreachedLine.Start);
                        ListReachedAnchor.Add(UnreachedLine.End);
                        ListUnreachedLine.RemoveAt(L);
                        HasReachedLine = true;
                    }
                }
            }

            foreach (SpellAnchorLine UnreachedLine in ListUnreachedLine)
            {
                ListLine.Remove(UnreachedLine);
            }
        }

        // The area of all the lines, in the frame of the map given. There is at least one.
        public SpellDamageArea GetArea(MapInfo Frame)
        {
            List<SpellDamageArea> ListLineArea = new List<SpellDamageArea>();
            foreach (SpellAnchorLine DrawnLine in ListLine)
            {
                ListLineArea.Add(DrawnLine.GetArea(Frame));
            }

            return new SpellDamageArea(ListLineArea);
        }
    }
}
