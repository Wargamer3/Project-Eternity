using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One creature a wind lifts, carries and sets down: up, across, then down to its landing.
    public sealed class CarriedCreature
    {
        public readonly PlayerCharacter Creature;
        // The chunk the creature leaves from, whose frame its start and its landing are in.
        private readonly MapInfo Frame;
        private readonly Vector3 Start;
        public readonly Vector3 Landing;
        private readonly float RiseUnits;

        public CarriedCreature(PlayerCharacter Creature, Vector3 Landing, int LiftFeet)
        {
            this.Creature = Creature;
            this.Landing = Landing;
            Frame = CombatFrame.FrameOf(Creature);
            Start = Creature.Position;
            RiseUnits = PracticeMath.ToUnits(LiftFeet);
        }

        public float GetLength()
        {
            return RiseUnits * 2f + Vector3.Distance(Start, Landing);
        }

        public void Leave()
        {
            Creature.Combat.Fall.BeginTraversal(Creature, Start.Z, null);
            Creature.Movement.CurrentPose = Pose.MidAir;
        }

        // Puts the creature where it is at the progress of the move, from 0 to 1.
        public void MoveTo(float Progress)
        {
            Vector3 Point = CombatFrame.PointForCreature(Creature, GetPoint(Progress), Frame);
            if (Creature.Movement.PhysicsDriven)
            {
                Creature.Movement.Physics.MoveTraversalBody(Creature, Point);
                Creature.Combat.Fall.NotePosition(Creature, Creature.Position.Z);
            }
            else
            {
                Creature.Movement.PlaceAt(Point);
            }
        }

        private Vector3 GetPoint(float Progress)
        {
            Vector3 Rise = Vector3.UnitZ * RiseUnits;
            float Covered = Progress * GetLength();
            float Across = Vector3.Distance(Start, Landing);
            if (Covered < RiseUnits)
            {
                return Start + Vector3.UnitZ * Covered;
            }

            if (Covered < RiseUnits + Across)
            {
                return Vector3.Lerp(Start, Landing, (Covered - RiseUnits) / Across) + Rise;
            }

            return Landing + Vector3.UnitZ * Math.Max(0f, GetLength() - Covered);
        }

        // The wind sets it down gently. One that flies holds its place there.
        public void Land()
        {
            Creature.Combat.Fall.Reset(Creature, Creature.Position.Z);
            if (Creature.CurrentHP > 0)
            {
                Creature.Movement.CurrentPose = Pose.Stand;
            }

            if (Creature.Combat.Flight != null)
            {
                Creature.Combat.Flight.SetPosition(Creature, false);
            }
        }
    }
}
