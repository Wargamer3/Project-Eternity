using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A player sits its character on the ground with a key, and lays it on its back with the same one. It stays there until it has something else to do.
    public sealed class RestMoves
    {
        public enum Postures { Standing, Sitting, OnBack }

        // What it needs clear around its middle for its legs, and for its head behind it. In meters of its model.
        private const float SeatLegMeters = .8f;
        private const float BackLegMeters = 1.05f;
        private const float BackHeadMeters = .85f;
        // A body doesn't mind what is lower than this.
        private const float LowestObstacleMeters = .2f;

        private readonly PlayerCharacter Character;
        private Postures Posture;

        public RestMoves(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public Postures GetPosture()
        {
            return Posture;
        }

        public bool IsResting()
        {
            return Posture != Postures.Standing;
        }

        // The key: it sits down, lies back, then sits up again. False when it stays as it is, without the room or the clips for it.
        public bool Change()
        {
            Postures NextPosture = Postures.Sitting;
            if (Posture == Postures.Sitting)
            {
                NextPosture = Postures.OnBack;
            }

            if (!Character.Animation.Rest.CanPass(NextPosture, Character.Animation.GetHandsName()) || !HasRoomFor(NextPosture))
            {
                return false;
            }

            Posture = NextPosture;
            return true;
        }

        public void GetUp()
        {
            Posture = Postures.Standing;
        }

        // How low the body is, for what goes over it and for those who look for it.
        public Pose GetPose()
        {
            if (Posture == Postures.OnBack)
            {
                return Pose.Crawl;
            }

            return Pose.Crouch;
        }

        private bool HasRoomFor(Postures WantedPosture)
        {
            float Yaw = ThirdPersonRig.YawOf(Character.RotationMatrix);
            Vector3 Ahead = new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0f);
            if (WantedPosture == Postures.OnBack)
            {
                return IsClear(Ahead, BackLegMeters) && IsClear(-Ahead, BackHeadMeters);
            }

            return IsClear(Ahead, SeatLegMeters);
        }

        private bool IsClear(Vector3 Direction, float Meters)
        {
            PhysicsManager Physics = Character.Movement.Physics;
            if (Physics == null)
            {
                return true;
            }

            float Way = Meters * ClipWay.BodyUnitsPerMeter * Character.Animation.BodyScale;
            return Physics.GetRoomAhead(Character, Direction, LowestObstacleMeters * PracticeMath.UnitsPerMeter, Way) >= Way;
        }
    }
}
