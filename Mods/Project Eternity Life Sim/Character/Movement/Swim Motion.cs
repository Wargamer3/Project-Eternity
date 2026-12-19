using ProjectEternity.Core.Graphics.Importing;
using System;
using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class SwimMotion
    {
        public bool Active { get; private set; }
        public float Blend { get; private set; }
        public float StrokeBlend { get; private set; }
        public float Effort;
        double IdleSeconds;
        double StrokeSeconds;
        GltfModel Model;
        int IdleTrack;
        int StrokeTrack;
        readonly List<Matrix4x4> ListGroundPose;
        readonly List<Matrix4x4> ListIdlePose;

        public SwimMotion()
        {
            ListGroundPose = new List<Matrix4x4>();
            ListIdlePose = new List<Matrix4x4>();
        }


        public void UpdateWater(PlayerCharacter Owner, MapInfo Map, WaterShift Water)
        {
            float Depth = 0f;
            if (Water.InWater)
            {
                WaterSample Sample = WaterPlace.Sample(Map.Water, Water.Position, WaterPlace.SwimBody, Map.Heights);
                float Bottom = Water.Surface - WaterPlace.Depth;
                if (Sample.Hit)
                {
                    Bottom = Sample.Bed;
                }
                else if (Map.Heights != null)
                {
                    float Height;
                    float GradeX;
                    float GradeY;
                    if (Map.Heights.Sample(Water.Position.X, Water.Position.Y, out Height, out GradeX, out GradeY))
                    {
                        Bottom = Height;
                    }
                }
                Depth = Water.Surface - Bottom;
            }
            float MinimumDepth = 18f;
            float MinimumImmersion = 12f;
            if (Active)
            {
                MinimumDepth = 15f;
                MinimumImmersion = 10f;
            }
            Active = Water.InWater && Depth >= MinimumDepth && Water.Surface - Water.Position.Z >= MinimumImmersion && !Owner.Movement.DungeonPose && !Owner.Movement.OnBike;
            if (Active && Owner.Movement.CurrentPose == Pose.MidAir)
            {
                Owner.Movement.CurrentPose = Pose.Stand;
            }
        }

        public void PoseBody(PlayerCharacter Owner, float Seconds)
        {
            if ((Owner.Movement.Parkour != null && Owner.Movement.Parkour.IsActive) || Owner.Movement.CurrentPose == Pose.Incapacitated)
            {
                Blend = 0f;
                return;
            }
            float Target = 0f;
            if (Active)
            {
                Target = 1f;
            }
            float Step = 1f - MathF.Exp(-6f * Seconds);
            Blend += (Target - Blend) * Step;
            if (MathF.Abs(Target - Blend) < .001f)
            {
                Blend = Target;
            }
            // Hold both cycle phases during the change of posture. Advancing
            // a full shoulder revolution while crossfading to sculling can
            // switch quaternion interpolation sides and snap the hand.
            if (Effort > .05f && Active)
            {
                StrokeBlend = Math.Min(1f, StrokeBlend + Seconds / .55f);
            }
            else
            {
                StrokeBlend = Math.Max(0f, StrokeBlend - Seconds / .55f);
            }
            if (StrokeBlend == 0f)
            {
                IdleSeconds += Seconds;
            }
            else if (StrokeBlend == 1f)
            {
                StrokeSeconds += Seconds * Math.Max(.65f, Effort);
            }
            if (Blend < .001f && !Active)
            {
                Blend = 0f;
                IdleSeconds = 0d;
                StrokeSeconds = 0d;
                return;
            }
            GltfModel Body = Owner.Animation.BodyModel;
            if (Model != Body)
            {
                Model = Body;
                IdleTrack = new List<string>(Body.AnimationNames).IndexOf("Treading Water");
                StrokeTrack = new List<string>(Body.AnimationNames).IndexOf("Swimming");
            }
            if (IdleTrack < 0 || StrokeTrack < 0)
            {
                return;
            }
            ArmatureInstance Armature = Body.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            ListGroundPose.Clear();
            ListIdlePose.Clear();
            foreach (NodeInstance GroundPoseNode in ListNodes)
            {
                ListGroundPose.Add(GroundPoseNode.LocalMatrix);
            }
            if (StrokeBlend < 1f)
            {
                Armature.SampleMotionFrame(IdleTrack, Convert.ToSingle(IdleSeconds), true);
                foreach (NodeInstance IdlePoseNode in ListNodes)
                {
                    ListIdlePose.Add(IdlePoseNode.LocalMatrix);
                }
            }
            if (StrokeBlend > 0f)
            {
                Armature.SampleMotionFrame(StrokeTrack, Convert.ToSingle(StrokeSeconds), true);
            }
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Matrix4x4 Swim = ListNodes[N].LocalMatrix;
                if (StrokeBlend > 0f && StrokeBlend < 1f)
                {
                    Swim = BlendPose(ListIdlePose[N], Swim, StrokeBlend);
                }
                Armature.SetLocalMatrix(ListNodes[N].Name, BlendPose(ListGroundPose[N], Swim, Blend));
            }
        }

        static Matrix4x4 BlendPose(Matrix4x4 Start, Matrix4x4 End, float Amount)
        {
            if (Amount <= 0f)
            {
                return Start;
            }
            if (Amount >= 1f)
            {
                return End;
            }
            Vector3 StartScale;
            Vector3 EndScale;
            Vector3 StartPosition;
            Vector3 EndPosition;
            Quaternion StartRotation;
            Quaternion EndRotation;
            Matrix4x4.Decompose(Start, out StartScale, out StartRotation, out StartPosition);
            Matrix4x4.Decompose(End, out EndScale, out EndRotation, out EndPosition);
            return Matrix4x4.CreateScale(Vector3.Lerp(StartScale, EndScale, Amount)) * Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(StartRotation, EndRotation,
                Amount)) * Matrix4x4.CreateTranslation(Vector3.Lerp(StartPosition, EndPosition, Amount));
        }
    }
}
