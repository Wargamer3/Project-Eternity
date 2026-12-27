using System;
using System.Numerics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weight of a body without a human skeleton: it steps as it turns, leans into its turns, its starts and its stops, and a blow shakes it. Its clips say nothing of them.
    // The seconds and the speeds are real ones, and the lengths are those of the model.
    public sealed class CreatureBalance
    {
        private const string RootName = "Root";
        private const float TurnFollowRate = 12f;
        private const float SpeedFollowRate = 5f;
        // It steps in place past this turn, in radians per second, with its feet that far from its middle.
        private const float SteppingTurnRate = .5f;
        private const float FootRadius = 10f;
        private const float LeanFollowRate = 9f;
        private const float LeanPerSpeedChange = .0022f;
        private const float LeanPerTurn = .0011f;
        private const float LargestLean = .16f;
        private const float JoltSeconds = .6f;
        private const float JoltRiseSeconds = .035f;
        private const float JoltFadeRate = 7f;
        private const float JoltSwayRate = 15f;
        private const float JoltRadians = .15f;
        private const float JoltLength = 2.6f;

        private bool HasPreviousYaw;
        private float PreviousYaw;
        private float TurnRate;
        // What its speed was a moment ago.
        private float FollowedSpeed;
        private float Pitch;
        private float Roll;
        // Where the last blow pushes the body, from the way it faces, and how strongly from 0 to 1.
        private Vector2 JoltPush;
        private float JoltElapsedSeconds;
        private bool IsPosed;
        private Matrix4x4 UnleanedRoot;

        public CreatureBalance()
        {
            JoltElapsedSeconds = JoltSeconds;
        }

        public bool IsSteppingAround()
        {
            return MathF.Abs(TurnRate) > SteppingTurnRate;
        }

        // How fast the feet go as the body turns in place.
        public float GetSteppingSpeed()
        {
            return MathF.Abs(TurnRate) * FootRadius;
        }

        // PushYaw: which way the blow goes, in the world. Strength: from 0 to 1.
        public void TakeBlow(float PushYaw, float FacingYaw, float Strength)
        {
            float Angle = PushYaw - FacingYaw;
            JoltPush = new Vector2(MathF.Sin(Angle), MathF.Cos(Angle)) * Strength;
            JoltElapsedSeconds = 0f;
        }

        public void Advance(float Yaw, float GroundSpeed, float Seconds)
        {
            if (Seconds <= 0f)
            {
                return;
            }

            if (HasPreviousYaw)
            {
                float NewTurnRate = Microsoft.Xna.Framework.MathHelper.WrapAngle(Yaw - PreviousYaw) / Seconds;
                TurnRate += (NewTurnRate - TurnRate) * (1f - MathF.Exp(-TurnFollowRate * Seconds));
            }

            HasPreviousYaw = true;
            PreviousYaw = Yaw;
            FollowedSpeed += (GroundSpeed - FollowedSpeed) * (1f - MathF.Exp(-SpeedFollowRate * Seconds));
            float WantedPitch = Math.Clamp((FollowedSpeed - GroundSpeed) * LeanPerSpeedChange, -LargestLean, LargestLean);
            float WantedRoll = Math.Clamp(-TurnRate * GroundSpeed * LeanPerTurn, -LargestLean, LargestLean);
            float FollowedShare = 1f - MathF.Exp(-LeanFollowRate * Seconds);
            Pitch += (WantedPitch - Pitch) * FollowedShare;
            Roll += (WantedRoll - Roll) * FollowedShare;
            JoltElapsedSeconds += Seconds;
        }

        // Leans the whole body around the ground it stands on, over the pose its clip just gave it.
        public void PoseBody(ArmatureInstance Armature)
        {
            NodeInstance Root = FindRoot(Armature);
            if (Root == null)
            {
                return;
            }

            float Jolt = GetJolt();
            Quaternion Lean = Quaternion.CreateFromAxisAngle(Vector3.UnitX, Pitch + JoltPush.Y * Jolt * JoltRadians)
                * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Roll - JoltPush.X * Jolt * JoltRadians);
            Matrix4x4 Leaned = Matrix4x4.CreateFromQuaternion(Lean);
            Leaned.Translation = new Vector3(JoltPush.X, 0f, JoltPush.Y) * (Jolt * JoltLength);
            UnleanedRoot = Root.LocalMatrix;
            IsPosed = true;
            Armature.SetLocalMatrix(RootName, UnleanedRoot * Leaned);
        }

        // The pose of the clip alone, so that a transition that leaves it isn't leaned twice.
        public void StandStraight(ArmatureInstance Armature)
        {
            if (IsPosed)
            {
                IsPosed = false;
                Armature.SetLocalMatrix(RootName, UnleanedRoot);
            }
        }

        // It gives way at once, and sways back.
        private float GetJolt()
        {
            if (JoltElapsedSeconds >= JoltSeconds)
            {
                return 0f;
            }

            float Rise = Math.Min(1f, JoltElapsedSeconds / JoltRiseSeconds);
            float Fade = 1f - JoltElapsedSeconds / JoltSeconds;
            return Rise * Fade * MathF.Exp(-JoltFadeRate * JoltElapsedSeconds) * MathF.Cos(JoltSwayRate * JoltElapsedSeconds);
        }

        private static NodeInstance FindRoot(ArmatureInstance Armature)
        {
            foreach (NodeInstance Bone in Armature.LogicalNodes)
            {
                if (Bone.Name == RootName)
                {
                    return Bone;
                }
            }

            return null;
        }
    }
}
