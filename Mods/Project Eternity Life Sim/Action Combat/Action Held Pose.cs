using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Graphics.Importing;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A looping clip a body holds in an action fight, over the steps of its legs: the chest and what it carries, and the legs as far as they stand still.
    public sealed class ActionHeldPose
    {
        private readonly float BlendRate;
        private readonly List<Matrix4x4> ListSteppingPose;
        // The spine and what it carries, on the skeleton they were found for.
        private readonly List<int> ListCarriedBone;
        private ArmatureInstance PosedArmature;
        private float Blend;
        private float ClipSeconds;

        public ActionHeldPose(float BlendRate)
        {
            this.BlendRate = BlendRate;
            ListSteppingPose = new List<Matrix4x4>();
            ListCarriedBone = new List<int>();
        }

        // While another clip owns the whole body, the pose it comes back to is already taken.
        public void Settle(bool IsHeld)
        {
            Blend = 0f;
            if (IsHeld)
            {
                Blend = 1f;
            }
        }

        // LegShare: how much of the clip the legs show, from 0 to 1.
        public void PoseBody(GltfModel BodyModel, string ClipName, bool IsHeld, float LegShare, float Seconds)
        {
            float Target = 0f;
            if (IsHeld)
            {
                Target = 1f;
            }

            Blend += (Target - Blend) * (1f - MathF.Exp(-Seconds * BlendRate));
            if (Blend < .01f)
            {
                return;
            }

            int Track = new List<string>(BodyModel.AnimationNames).IndexOf(ClipName);
            if (Track < 0 || !BodyModel.HasReadAnimation(ClipName))
            {
                return;
            }

            ArmatureInstance Armature = BodyModel.Armature;
            FindCarriedBones(Armature);
            ListSteppingPose.Clear();
            foreach (NodeInstance Bone in Armature.LogicalNodes)
            {
                ListSteppingPose.Add(Bone.LocalMatrix);
            }

            ClipSeconds = (ClipSeconds + Seconds) % Convert.ToSingle(BodyModel.AnimationDuration(ClipName));
            Armature.SampleMotionFrame(Track, ClipSeconds, false);
            for (int B = 0; B < ListSteppingPose.Count; B++)
            {
                float Share = Blend;
                if (!ListCarriedBone.Contains(B))
                {
                    Share = Blend * LegShare;
                }

                Matrix4x4 Pose = SeatMotion.Blend(ListSteppingPose[B], Armature.LogicalNodes[B].LocalMatrix, Share);
                Armature.SetLocalMatrix(Armature.LogicalNodes[B].Name, Pose);
            }
        }

        private void FindCarriedBones(ArmatureInstance Armature)
        {
            if (PosedArmature == Armature)
            {
                return;
            }

            PosedArmature = Armature;
            ListCarriedBone.Clear();
            for (int B = 0; B < Armature.LogicalNodes.Count; B++)
            {
                NodeInstance Bone = Armature.LogicalNodes[B];
                while (Bone != null && !Bone.Name.EndsWith("Spine", StringComparison.Ordinal))
                {
                    Bone = Bone.VisualParent;
                }

                if (Bone != null)
                {
                    ListCarriedBone.Add(B);
                }
            }
        }
    }
}
