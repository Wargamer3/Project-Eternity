using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Graphics.Importing;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A blow of a body that goes on walking, running or jumping: the legs keep their steps, and the trunk and the arms make the blow over them.
    public sealed class BlowOverSteps
    {
        // The spine shares the turn of the chest.
        private static readonly string[] ArraySpineName = new string[] { "Spine", "Spine1", "Spine2" };
        // How far the chest turns from where the legs go. Those of a blow made on the spot turn the hips with it.
        private const float LargestTurn = 1.4f;
        private const float BlendRate = 16f;

        private readonly PlayerCharacter Character;
        private readonly List<int> ListCarriedBone;
        private readonly List<Matrix4x4> ListSteppingPose;
        // What the trunk and the arms were last seen in, and what they were in when the next blow began.
        private readonly List<Matrix4x4> ListShownPose;
        private readonly List<Matrix4x4> ListLeftPose;
        private ArmatureInstance PosedArmature;
        private string ClipName;
        private double ClipSeconds;
        private double EndSeconds;
        private bool IsMade;
        private float Blend;
        // The part of the pose of the blow before this one that still shows, and how long it takes to go.
        private float LeftShare;
        private float LeaveSeconds;

        public BlowOverSteps(PlayerCharacter Character)
        {
            this.Character = Character;
            ListCarriedBone = new List<int>();
            ListSteppingPose = new List<Matrix4x4>();
            ListShownPose = new List<Matrix4x4>();
            ListLeftPose = new List<Matrix4x4>();
            ClipName = string.Empty;
        }

        // FromWholeBody: the body was in the middle of this blow as it started to move, and its transition takes it from there.
        public void Begin(string ClipName, double EndSeconds, bool FromWholeBody)
        {
            LeftShare = 0f;
            if (FromWholeBody)
            {
                Blend = 1f;
            }
            else if (Blend > .01f && ListShownPose.Count > 0)
            {
                ListLeftPose.Clear();
                ListLeftPose.AddRange(ListShownPose);
                LeftShare = 1f;
                LeaveSeconds = MotionEase.GetSeconds(ClipName);
            }

            this.ClipName = ClipName;
            this.EndSeconds = EndSeconds;
            IsMade = true;
        }

        public void SetSeconds(double Seconds)
        {
            ClipSeconds = Seconds;
        }

        public double GetSeconds()
        {
            return ClipSeconds;
        }

        public bool IsPlaying()
        {
            return IsMade && ClipSeconds < EndSeconds;
        }

        // The arms go back to what they carry.
        public void Stop()
        {
            IsMade = false;
        }

        // Something else took the whole body.
        public void Cut()
        {
            IsMade = false;
            Blend = 0f;
            LeftShare = 0f;
        }

        // After the steps posed the body.
        public void PoseBody(GltfModel BodyModel, float Seconds)
        {
            float Target = 0f;
            if (IsPlaying())
            {
                Target = 1f;
            }

            Blend += (Target - Blend) * (1f - MathF.Exp(-Seconds * BlendRate));
            if (Blend < .01f && Target == 0f)
            {
                Cut();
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

            Armature.SampleMotionFrame(Track, Convert.ToSingle(Math.Min(ClipSeconds, EndSeconds)), false);
            float WantedTurn = Math.Clamp(GetTurn(Armature), -LargestTurn, LargestTurn);
            for (int B = 0; B < ListSteppingPose.Count; B++)
            {
                Matrix4x4 Pose = ListSteppingPose[B];
                if (ListCarriedBone.Contains(B))
                {
                    Pose = SeatMotion.Blend(Pose, Armature.LogicalNodes[B].LocalMatrix, Blend);
                }

                Armature.LogicalNodes[B].LocalMatrix = Pose;
            }

            TurnChest(Armature, (WantedTurn - GetTurn(Armature)) * Blend);
            EaseFromBlowBefore(Armature, Seconds);
        }

        // Where the chest faces, from ahead of the body to its left.
        private static float GetTurn(ArmatureInstance Armature)
        {
            Vector3 Across = GetPlace(Armature, "LeftArm") - GetPlace(Armature, "RightArm");
            return MathF.Atan2(-Across.Z, Across.X);
        }

        private static Vector3 GetPlace(ArmatureInstance Armature, string BoneName)
        {
            return Armature.LogicalNodes[SeatMotion.Find(Armature.LogicalNodes, BoneName)].ModelMatrix.Translation;
        }

        private static void TurnChest(ArmatureInstance Armature, float Turn)
        {
            Quaternion Share = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Turn / ArraySpineName.Length);
            foreach (string BoneName in ArraySpineName)
            {
                int Bone = SeatMotion.Find(Armature.LogicalNodes, BoneName);
                SeatMotion.Move(Armature, Armature.LogicalNodes[Bone], Share, Armature.LogicalNodes[Bone].ModelMatrix.Translation);
                bool[] ArrayPosed = new bool[Armature.LogicalNodes.Count];
                ArrayPosed[Bone] = true;
                FootPlant.SettleChildren(Armature, Armature.LogicalNodes, ArrayPosed);
            }
        }

        // The steps don't wait: only the trunk and the arms go from a blow to the next.
        private void EaseFromBlowBefore(ArmatureInstance Armature, float Seconds)
        {
            if (LeftShare > 0f)
            {
                LeftShare = Math.Max(0f, LeftShare - Seconds / LeaveSeconds);
                float Share = LeftShare * LeftShare * (3f - 2f * LeftShare);
                for (int C = 0; C < ListCarriedBone.Count; C++)
                {
                    NodeInstance Bone = Armature.LogicalNodes[ListCarriedBone[C]];
                    Bone.LocalMatrix = SeatMotion.Blend(Bone.LocalMatrix, ListLeftPose[C], Share);
                }
            }

            ListShownPose.Clear();
            foreach (int CarriedBone in ListCarriedBone)
            {
                ListShownPose.Add(Armature.LogicalNodes[CarriedBone].LocalMatrix);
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
            LeftShare = 0f;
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
