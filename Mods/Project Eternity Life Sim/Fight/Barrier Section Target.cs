using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A section of a spell's barrier a creature acts on, as a section of a wall of stone it Strikes or casts a spell at to break it.
    public sealed class BarrierSectionTarget
    {
        public readonly SpellBarrier Barrier;
        public readonly BarrierSection Section;

        public BarrierSectionTarget(SpellBarrier Barrier, BarrierSection Section)
        {
            this.Barrier = Barrier;
            this.Section = Section;
        }

        // Why the creature can't reach the foot of the section from where it stands, with the reach given past its own space. Empty when it can.
        public string GetMeleeReachError(PlayerCharacter Creature, float ReachFeet)
        {
            Vector3 CreaturePoint = Barrier.ToBarrierFrame(Creature.Position, CombatFrame.FrameOf(Creature));
            float MeleeReachUnits = PracticeMath.ToUnits(ReachFeet) + Creature.CreatureSize.GetSpaceRadiusUnits() + .01f;
            if (Section.GetGroundDistance(CreaturePoint) > MeleeReachUnits)
            {
                return "Out of reach.";
            }

            return string.Empty;
        }

        // Why the creature can't reach the middle of the section from afar: farther than the range given, or along a line something stops, as the world or a
        // barrier that stops effects other than the section itself. Empty when it can.
        public string GetRangedReachError(Skirmish Fight, PlayerCharacter Creature, float RangeUnits)
        {
            Vector3 CreaturePoint = Barrier.ToBarrierFrame(Creature.Position, CombatFrame.FrameOf(Creature));
            Vector3 SectionCenter = Section.GetCenter();
            if (Vector3.Distance(CreaturePoint, SectionCenter) > RangeUnits)
            {
                return "Out of range.";
            }

            Vector3 From = CreaturePoint + SpellBarrier.LineRise;
            if (RangedCover.IsLineObstructed(Barrier.Frame, From, SectionCenter))
            {
                return "No clear line of effect.";
            }

            foreach (SpellBarrier OtherBarrier in Fight.GetSpellBarriers())
            {
                BarrierSection CrossedSection = OtherBarrier.GetCrossedSection(OtherBarrier.ToBarrierFrame(From, Barrier.Frame), OtherBarrier.ToBarrierFrame(SectionCenter, Barrier.Frame));
                if (OtherBarrier.Form.BlocksEffect && CrossedSection != null && CrossedSection != Section)
                {
                    return "No clear line of effect.";
                }
            }

            return string.Empty;
        }
    }
}
