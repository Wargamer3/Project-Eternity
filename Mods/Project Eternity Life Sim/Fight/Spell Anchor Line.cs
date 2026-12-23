using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A line a spell draws between two anchors, 5 feet wide, from the middle of one to the middle of the other wherever they stand.
    public sealed class SpellAnchorLine
    {
        private const float WidthFeet = 5f;

        public readonly SpellAnchor Start;
        public readonly SpellAnchor End;

        public SpellAnchorLine(SpellAnchor Start, SpellAnchor End)
        {
            this.Start = Start;
            this.End = End;
        }

        // How far apart the two anchors stand, from the edge of one to the edge of the other.
        public float GetGapUnits()
        {
            MapInfo Frame = null;
            if (Start.Creature != null)
            {
                Frame = CombatFrame.FrameOf(Start.Creature);
            }
            else if (End.Creature != null)
            {
                Frame = CombatFrame.FrameOf(End.Creature);
            }

            float Distance = Vector3.Distance(Start.GetPosition(Frame), End.GetPosition(Frame));
            return Math.Max(0f, Distance - Start.GetSpaceRadiusUnits() - End.GetSpaceRadiusUnits());
        }

        public bool Joins(SpellAnchor FirstAnchor, SpellAnchor SecondAnchor)
        {
            return (Start.IsSameAs(FirstAnchor) && End.IsSameAs(SecondAnchor)) || (Start.IsSameAs(SecondAnchor) && End.IsSameAs(FirstAnchor));
        }

        // The creatures whose space the line passes through, counted as for the line of a spell: its middle passes no farther from theirs than its half and theirs.
        public SpellDamageArea GetArea(MapInfo Frame)
        {
            Vector3 StartPosition = Start.GetPosition(Frame);
            Vector3 Way = End.GetPosition(Frame) - StartPosition;
            float Length = new Vector2(Way.X, Way.Y).Length();
            return new SpellDamageArea(Frame, SpellDamageArea.Shapes.Line, StartPosition, Way, Length, PracticeMath.ToUnits(WidthFeet));
        }
    }
}
