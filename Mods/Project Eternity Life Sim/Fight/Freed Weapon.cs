using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A weapon its wielder released to fight on its own: it flies and Strikes at the end of each turn of its wielder until it falls. It isn't one of the bodies of the fight:
    // it has no turn of its own and no reaction, stands in the way of nobody and can't be a target.
    public sealed class FreedWeapon
    {
        // How far from its wielder it leaves the hand that held it.
        private const float HandDistance = .6f * PracticeMath.UnitsPerMeter;

        public readonly Weapon Weapon;
        public readonly PlayerCharacter Wielder;
        public readonly FreedWeaponRules Rules;
        // What shows it in the air.
        public readonly FreedWeaponMotion Motion;
        // The chunk it flies over, whose frame its position is in: where the feet of a creature in its place would be.
        public MapInfo Frame;
        public Vector3 Position;
        // It falls to the ground once its last motion is over.
        public bool IsFalling;

        // Made while the wielder still holds the weapon.
        public FreedWeapon(Weapon Weapon, PlayerCharacter Wielder, FreedWeaponRules Rules)
        {
            this.Weapon = Weapon;
            this.Wielder = Wielder;
            this.Rules = Rules;
            Frame = CombatFrame.FrameOf(Wielder);
            Position = Wielder.Position;
            Vector3 Facing = new Vector3(Wielder.RotationMatrix.Backward.X, Wielder.RotationMatrix.Backward.Z, 0f);
            Vector3 HandSide = new Vector3(-Facing.Y, Facing.X, 0f);
            if (Wielder.Combat.OtherWeapon == Weapon)
            {
                HandSide = -HandSide;
            }

            Motion = new FreedWeaponMotion(Position, HandSide * HandDistance, MathF.Atan2(Facing.Y, Facing.X));
        }

        // Its attacker where it is now, made for one turn: no condition and no attack penalty lasts to its next one. It is on the side of its wielder, and nothing of what the
        // wielder can do adds to it.
        public PlayerCharacter CreateStriker()
        {
            PlayerCharacter Striker = new PlayerCharacter(null, Frame, Position);
            Striker.Name = Wielder.Name + "'s " + Weapon.Name;
            Striker.Level = Wielder.Level;
            Striker.MaxHP = 1;
            Striker.CurrentHP = 1;
            Striker.Combat.FreedWeapon = this;
            Striker.Combat.Owner = Wielder;
            Striker.Combat.CombatEncounter = Wielder.Combat.CombatEncounter;
            Striker.Combat.Weapon = Weapon;
            Striker.Combat.ListWeapon = new List<Weapon>();
            Striker.Combat.ListWeapon.Add(Weapon);
            return Striker;
        }

        // It flies through the points, in the frame of its chunk, to the last one. Returns the seconds of the flight.
        public float FlyThrough(List<Vector3> ListPoint)
        {
            Vector3 End = ListPoint[ListPoint.Count - 1];
            Vector3 Shift = ChunkOrigin.Shift(Frame);
            MapInfo EndFrame = ChunkCross.At(End.X + Shift.X, End.Y + Shift.Z);
            if (EndFrame == null)
            {
                EndFrame = Frame;
            }

            List<Vector3> ListFlightPoint = new List<Vector3>();
            foreach (Vector3 FlightPoint in ListPoint)
            {
                ListFlightPoint.Add(ChunkOrigin.Rebase(FlightPoint, Frame, EndFrame));
            }

            Motion.ChangeFrame(Frame, EndFrame);
            Frame.ListFreedWeapon.Remove(this);
            EndFrame.ListFreedWeapon.Add(this);
            Frame = EndFrame;
            Position = ListFlightPoint[ListFlightPoint.Count - 1];
            return Motion.StartFlight(ListFlightPoint);
        }

        // It blows at the target. Returns the seconds until the blow reaches it.
        public float StartBlow(PlayerCharacter Target, bool HitsTarget)
        {
            return Motion.StartBlow(CombatFrame.PositionIn(Target, Frame), HitsTarget);
        }
    }
}
