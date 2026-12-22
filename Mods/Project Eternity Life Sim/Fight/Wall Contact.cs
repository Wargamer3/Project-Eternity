using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Whether a creature stands beside a wall or another upright surface, as one a vine can crush against it: something solid of the world within the distance of
    // its space in one of eight directions at the height of its middle, or a standing upright section of a barrier that stops creatures.
    public static class WallContact
    {
        private const int Directions = 8;

        public static bool IsBesideWall(Skirmish Fight, PlayerCharacter Creature, float Feet)
        {
            float ReachUnits = Creature.CreatureSize.GetSpaceRadiusUnits() + PracticeMath.ToUnits(Feet);
            MapInfo Frame = CombatFrame.FrameOf(Creature);
            Vector3 Middle = Creature.Position + SpellBarrier.LineRise;
            for (int D = 0; D < Directions; D++)
            {
                float Angle = MathHelper.TwoPi * D / Directions;
                Vector3 Reached = Middle + new Vector3((float)Math.Cos(Angle), (float)Math.Sin(Angle), 0f) * ReachUnits;
                if (RangedCover.IsLineObstructed(Frame, Middle, Reached))
                {
                    return true;
                }
            }

            foreach (SpellBarrier StandingBarrier in Fight.GetSpellBarriers())
            {
                if (!StandingBarrier.Form.BlocksMovement)
                {
                    continue;
                }

                Vector3 CreaturePoint = StandingBarrier.ToBarrierFrame(Creature.Position, Frame);
                foreach (BarrierSection Section in StandingBarrier.ListSection)
                {
                    if (!Section.IsDestroyed && Section.Orientation == BarrierSection.Orientations.Upright && Section.GetGroundDistance(CreaturePoint) <= ReachUnits)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
