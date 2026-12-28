using System;
using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics.Importing;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The pose of a body behind a wall of any height: the one of the lower of the two nearest postures plays, and the other is blended over it. The hands and the feet
    // stay on what they touch in both, as the wall and the ground are at the same place.
    public sealed class CoverPose
    {
        private static readonly List<string> ListLimbSide = new List<string> { "Left", "Right" };

        private readonly PlayerCharacter Character;
        private readonly List<Matrix4x4> ListLowerPose;
        private readonly List<Matrix4x4> ListLowerLimb;
        private readonly List<Matrix4x4> ListUpperLimb;
        private CoverPosture Lower;
        private CoverPosture Upper;
        // How much of the upper posture the body has.
        private float UpperShare;
        // Where the clip of the upper posture is among those of the body.
        private string TrackClip;
        private int Track;

        public CoverPose(PlayerCharacter Character)
        {
            this.Character = Character;
            ListLowerPose = new List<Matrix4x4>();
            ListLowerLimb = new List<Matrix4x4>();
            ListUpperLimb = new List<Matrix4x4>();
            Lower = CoverPosture.Low;
            Upper = CoverPosture.Low;
        }

        // For a wall this high. LooksOver: the body rises to see over the top instead of hiding behind it.
        public void SetHeight(float Height, bool LooksOver)
        {
            Lower = CoverPosture.Tucked;
            Upper = CoverPosture.Tucked;
            UpperShare = 0f;
            foreach (CoverPosture ActivePosture in CoverPosture.ListPosture)
            {
                Upper = ActivePosture;
                if (ActivePosture.GetHeight(LooksOver) > Height)
                {
                    break;
                }

                Lower = ActivePosture;
            }

            if (Lower != Upper)
            {
                float LowerHeight = Lower.GetHeight(LooksOver);
                UpperShare = Math.Clamp((Height - LowerHeight) / (Upper.GetHeight(LooksOver) - LowerHeight), 0f, 1f);
            }
        }

        // The clip of the action in the posture that plays. Null for a body without it.
        public string GetClip(string ActionName, string HandsName)
        {
            return CharacterAnimation.FindClip(Character.Animation.BodyModel, Lower.ClipPrefix + ActionName + " " + HandsName);
        }

        public float GetStrideMeters()
        {
            return Lower.StrideMeters + (Upper.StrideMeters - Lower.StrideMeters) * UpperShare;
        }

        // Starts reading the clips of the action in every posture in the background.
        public void PrepareClips(string ActionName, string HandsName)
        {
            foreach (CoverPosture ReadPosture in CoverPosture.ListPosture)
            {
                Character.Animation.BodyModel.PrepareAnimation(CharacterAnimation.FindClip(Character.Animation.BodyModel, ReadPosture.ClipPrefix + ActionName + " " + HandsName));
            }
        }

        // After the body took the pose of the clip of the action, at the same moment of the other one.
        public void PoseBody(string ActionName, string HandsName)
        {
            string UpperClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, Upper.ClipPrefix + ActionName + " " + HandsName);
            if (UpperShare <= 0f || UpperClip == null || !Character.Animation.BodyModel.HasReadAnimation(UpperClip))
            {
                return;
            }

            ArmatureInstance Armature = Character.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNode = Armature.LogicalNodes;
            ListLowerPose.Clear();
            foreach (NodeInstance PosedNode in ListNode)
            {
                ListLowerPose.Add(PosedNode.LocalMatrix);
            }

            NoteLimbs(ListNode, ListLowerLimb);
            if (TrackClip != UpperClip)
            {
                TrackClip = UpperClip;
                Track = new List<string>(Character.Animation.BodyModel.AnimationNames).IndexOf(UpperClip);
            }

            Armature.SampleMotionFrame(Track, Convert.ToSingle(Character.Animation.BodyModel.AnimationSeconds), false);
            NoteLimbs(ListNode, ListUpperLimb);
            for (int N = 0; N < ListNode.Count; N++)
            {
                Armature.SetLocalMatrix(ListNode[N].Name, SeatMotion.Blend(ListLowerPose[N], ListNode[N].LocalMatrix, UpperShare));
            }

            for (int S = 0; S < ListLimbSide.Count; S++)
            {
                PlaceLimb(Armature, ListNode, ListLimbSide[S], "UpLeg", "Leg", "Foot", S * 4);
                PlaceLimb(Armature, ListNode, ListLimbSide[S], "Arm", "ForeArm", "Hand", S * 4 + 2);
            }
        }

        // For each side: the knee and the foot, then the elbow and the hand.
        private static void NoteLimbs(IReadOnlyList<NodeInstance> ListNode, List<Matrix4x4> ListLimb)
        {
            ListLimb.Clear();
            foreach (string LimbSide in ListLimbSide)
            {
                foreach (string JointName in new List<string> { "Leg", "Foot", "ForeArm", "Hand" })
                {
                    ListLimb.Add(ListNode[SeatMotion.Find(ListNode, LimbSide + JointName)].ModelMatrix);
                }
            }
        }

        private void PlaceLimb(ArmatureInstance Armature, IReadOnlyList<NodeInstance> ListNode, string LimbSide, string UpperName, string MiddleName, string EndName, int FirstJoint)
        {
            Vector3 Middle = Vector3.Lerp(ListLowerLimb[FirstJoint].Translation, ListUpperLimb[FirstJoint].Translation, UpperShare);
            Matrix4x4 End = SeatMotion.Blend(ListLowerLimb[FirstJoint + 1], ListUpperLimb[FirstJoint + 1], UpperShare);
            Vector3 Start = ListNode[SeatMotion.Find(ListNode, LimbSide + UpperName)].ModelMatrix.Translation;
            Vector3 EndScale;
            Quaternion EndTurn;
            Vector3 EndPlace;
            Matrix4x4.Decompose(End, out EndScale, out EndTurn, out EndPlace);
            SeatMotion.PlaceLimb(Armature, ListNode, LimbSide + UpperName, LimbSide + MiddleName, LimbSide + EndName, EndPlace, EndTurn, Middle - (Start + EndPlace) * .5f);
        }
    }
}
