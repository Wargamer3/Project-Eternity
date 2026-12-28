using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Whether a straight move never puts its mover in danger, as a flight that ends before it brings an ally to a foe: it comes no nearer to an enemy the mover knows of,
    // and ends out of the spells that would harm it, where it won't fall.
    public static class SafeMove
    {
        private const float ToleranceFeet = 1f;

        // The end is in the frame of the mover's chunk.
        public static bool IsSafe(Skirmish Fight, GrantedMove Move, Vector3 End)
        {
            // A flight that lasts as long as the move lets go of its mover at the end.
            bool FallsAtEnd = Move.GivenFlight != null && !LandingSpace.IsOnGround(Move.Mover, End);
            return !FallsAtEnd && !GoesTowardEnemy(Fight, Move.Mover, End) && !EndsInHarmfulZone(Fight, Move.Mover, End);
        }

        private static bool GoesTowardEnemy(Skirmish Fight, PlayerCharacter Mover, Vector3 End)
        {
            foreach (PlayerCharacter Enemy in Fight.Bodies)
            {
                if (Enemy.CurrentHP <= 0 || !Fight.Relations.IsHostile(Mover, Enemy) || !EncounterAwareness.CanTarget(Fight, Mover, Enemy))
                {
                    continue;
                }

                Vector3 EnemyPosition = CombatFrame.PositionSeenBy(Mover, Enemy);
                float StartDistance = Vector3.Distance(Mover.Position, EnemyPosition);
                if (GetNearestDistance(Mover.Position, End, EnemyPosition) < StartDistance - PracticeMath.ToUnits(ToleranceFeet))
                {
                    return true;
                }
            }

            return false;
        }

        // How near the straight way from the start to the end comes to the point.
        private static float GetNearestDistance(Vector3 Start, Vector3 End, Vector3 Point)
        {
            Vector3 Way = End - Start;
            float LengthSquared = Way.LengthSquared();
            if (LengthSquared <= 0f)
            {
                return Vector3.Distance(Start, Point);
            }

            float Share = Math.Clamp(Vector3.Dot(Point - Start, Way) / LengthSquared, 0f, 1f);
            return Vector3.Distance(Start + Way * Share, Point);
        }

        // The zones of its enemies harm it, and so do those of anyone that act on the squares creatures enter, as spikes.
        private static bool EndsInHarmfulZone(Skirmish Fight, PlayerCharacter Mover, Vector3 End)
        {
            foreach (SpellZone PlacedZone in Fight.GetSpellZones())
            {
                bool IsHarmful = PlacedZone.Squares != null || Fight.Relations.IsHostile(PlacedZone.SourceSpell.SpellUser, Mover);
                bool HoldsMover = PlacedZone.ContainsSpaceAt(End, CombatFrame.FrameOf(Mover), SpellDamageArea.GetLargerSpaceUnits(Mover));
                if (IsHarmful && HoldsMover && PlacedZone.SourceSpell.SourceCastableSpell.CanAffect(Fight, Mover))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
