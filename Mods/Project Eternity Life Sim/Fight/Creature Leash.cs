using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature a spell ties to another one or to a place: it can't go farther from it than the length.
    public sealed class CreatureLeash
    {
        // A creature at the very end of its leash can still move around its anchor.
        private const float SlackUnits = 2f;
        // How much farther than the length an anchor goes before the leash breaks.
        private const float BreakingFeet = 2.5f;

        public readonly ActiveSpell SourceSpell;
        public readonly PlayerCharacter Creature;
        public readonly SpellAnchor Anchor;
        public readonly bool DragsCreature;
        // From the middle of one to the middle of the other.
        public readonly float LengthUnits;

        public CreatureLeash(ActiveSpell SourceSpell, PlayerCharacter Creature, SpellAnchor Anchor, float LengthUnits, bool DragsCreature)
        {
            this.SourceSpell = SourceSpell;
            this.Creature = Creature;
            this.Anchor = Anchor;
            this.LengthUnits = LengthUnits;
            this.DragsCreature = DragsCreature;
        }

        // LengthFeet: from the space of one creature to that of the other, or from the middle of a place. 0 for the distance they are at now.
        public static CreatureLeash Create(ActiveSpell SourceSpell, PlayerCharacter Creature, PlayerCharacter Holder, SpellLeash Rules)
        {
            if (Rules.Anchor == SpellLeash.Anchors.CastPlace)
            {
                SpellAnchor Place = new SpellAnchor(CombatFrame.FrameOf(Creature), Creature.Position);
                return new CreatureLeash(SourceSpell, Creature, Place, PracticeMath.ToUnits(Rules.LengthFeet), Rules.DragsCreature);
            }

            float LengthUnits = CombatFrame.Distance(Creature, Holder);
            if (Rules.LengthFeet > 0)
            {
                LengthUnits = Math.Max(OverworldEncounter.GetReachUnits(Holder, Creature, Rules.LengthFeet), OverworldEncounter.GetAdjacentDistanceUnits(Holder, Creature));
            }

            return new CreatureLeash(SourceSpell, Creature, new SpellAnchor(Holder), LengthUnits, Rules.DragsCreature);
        }

        private float GetDistance(Vector3 Point, MapInfo Frame)
        {
            return Vector3.Distance(Point, Anchor.GetPosition(Frame));
        }

        // True when the creature can't go from the start to the point: it is out of its leash there, and farther than it was. The points are in the frame.
        public bool Stops(Vector3 Start, Vector3 Point, MapInfo Frame)
        {
            float Distance = GetDistance(Point, Frame);
            return Distance > LengthUnits + SlackUnits && Distance > GetDistance(Start, Frame) + SlackUnits;
        }

        public bool IsStretched()
        {
            return GetDistance(Creature.Position, CombatFrame.FrameOf(Creature)) > LengthUnits + SlackUnits;
        }

        // True when what the creature is tied to is too far for the leash to hold.
        public bool IsBroken()
        {
            return Anchor.Creature != null && GetDistance(Creature.Position, CombatFrame.FrameOf(Creature)) > LengthUnits + PracticeMath.ToUnits(BreakingFeet);
        }

        // Where the creature is once its anchor pulled it, at the end of the leash on its own side of the anchor. In the frame of its chunk.
        public Vector3 GetDraggedPosition()
        {
            Vector3 AnchorPosition = Anchor.GetPosition(CombatFrame.FrameOf(Creature));
            Vector3 FromAnchor = Creature.Position - AnchorPosition;
            float Distance = FromAnchor.Length();
            if (Distance < .01f)
            {
                return Creature.Position;
            }

            return AnchorPosition + FromAnchor * (LengthUnits / Distance);
        }
    }
}
