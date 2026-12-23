using System;
using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Turns a pose of a body into the one a mirror shows, where the left hand does what the right one did. The bones of the two sides don't have quite the same axes, so each
    // is compared with the other in the pose the body was modelled in.
    public sealed class MirroredRig
    {
        private const int NoBone = -1;

        private static readonly Matrix4x4 BodyMirror = Matrix4x4.CreateScale(-1f, 1f, 1f);

        public readonly ArmatureInstance Armature;
        // The bone of the other side, or the bone itself in the middle of the body. NoBone for one that only follows a limb and has no equal on the other.
        private readonly List<int> ListOtherSideBone;
        private readonly List<int> ListParentBone;
        // From the space of a bone to the one of its other side, seen in the mirror, and back.
        private readonly List<Matrix4x4> ListBoneMirror;
        private readonly List<Matrix4x4> ListInverseBoneMirror;
        private readonly List<int> ListLeftArmBone;
        private readonly List<Matrix4x4> ListPose;

        public MirroredRig(ArmatureInstance Armature)
        {
            this.Armature = Armature;
            ListOtherSideBone = new List<int>();
            ListParentBone = new List<int>();
            ListBoneMirror = new List<Matrix4x4>();
            ListInverseBoneMirror = new List<Matrix4x4>();
            ListLeftArmBone = new List<int>();
            ListPose = new List<Matrix4x4>();
            IReadOnlyList<NodeInstance> ListBone = Armature.LogicalNodes;
            for (int B = 0; B < ListBone.Count; B++)
            {
                ListOtherSideBone.Add(FindOtherSide(ListBone, B));
                ListParentBone.Add(FindParent(ListBone, B));
                if (IsInLeftArm(ListBone[B]))
                {
                    ListLeftArmBone.Add(B);
                }
            }

            SavePose();
            Armature.SetPoseTransforms();
            for (int B = 0; B < ListBone.Count; B++)
            {
                Matrix4x4 OtherSideInverse;
                Matrix4x4.Invert(ListBone[ListOtherSideBone[B]].ModelMatrix, out OtherSideInverse);
                Matrix4x4 BoneMirror = ListBone[B].ModelMatrix * BodyMirror * OtherSideInverse;
                Matrix4x4 InverseBoneMirror;
                Matrix4x4.Invert(BoneMirror, out InverseBoneMirror);
                ListBoneMirror.Add(BoneMirror);
                ListInverseBoneMirror.Add(InverseBoneMirror);
            }

            for (int B = 0; B < ListBone.Count; B++)
            {
                Armature.SetLocalMatrix(ListBone[B].Name, ListPose[B]);
                if (!HasSameParentOnBothSides(B))
                {
                    ListOtherSideBone[B] = NoBone;
                }
            }
        }

        public void MirrorBody()
        {
            SavePose();
            for (int B = 0; B < ListPose.Count; B++)
            {
                TakeOtherSide(B);
            }
        }

        // The left arm does what the right one does, and the rest of the body keeps its pose.
        public void MirrorRightArm()
        {
            SavePose();
            foreach (int LeftArmBone in ListLeftArmBone)
            {
                TakeOtherSide(LeftArmBone);
            }
        }

        private void TakeOtherSide(int Bone)
        {
            int OtherSideBone = ListOtherSideBone[Bone];
            if (OtherSideBone == NoBone)
            {
                return;
            }

            Matrix4x4 ParentMirror = BodyMirror;
            if (ListParentBone[Bone] != NoBone)
            {
                ParentMirror = ListInverseBoneMirror[ListParentBone[Bone]];
            }

            Armature.SetLocalMatrix(Armature.LogicalNodes[Bone].Name, ListBoneMirror[Bone] * ListPose[OtherSideBone] * ParentMirror);
        }

        private void SavePose()
        {
            ListPose.Clear();
            foreach (NodeInstance PosedBone in Armature.LogicalNodes)
            {
                ListPose.Add(PosedBone.LocalMatrix);
            }
        }

        private bool HasSameParentOnBothSides(int Bone)
        {
            int Parent = ListParentBone[Bone];
            int OtherSideParent = ListParentBone[ListOtherSideBone[Bone]];
            if (Parent == NoBone || ListOtherSideBone[Parent] == NoBone)
            {
                return OtherSideParent == Parent;
            }

            return OtherSideParent == ListOtherSideBone[Parent];
        }

        private static int FindOtherSide(IReadOnlyList<NodeInstance> ListBone, int Bone)
        {
            string Name = ListBone[Bone].Name;
            string OtherSideName = Name.Replace("Left", "Right");
            if (OtherSideName == Name)
            {
                OtherSideName = Name.Replace("Right", "Left");
            }

            for (int B = 0; B < ListBone.Count; B++)
            {
                if (ListBone[B].Name == OtherSideName)
                {
                    return B;
                }
            }

            return Bone;
        }

        private static int FindParent(IReadOnlyList<NodeInstance> ListBone, int Bone)
        {
            for (int B = 0; B < ListBone.Count; B++)
            {
                if (ListBone[B] == ListBone[Bone].VisualParent)
                {
                    return B;
                }
            }

            return NoBone;
        }

        private static bool IsInLeftArm(NodeInstance Bone)
        {
            NodeInstance ActiveBone = Bone;
            while (ActiveBone != null)
            {
                if (ActiveBone.Name.EndsWith(":LeftShoulder", StringComparison.Ordinal))
                {
                    return true;
                }

                ActiveBone = ActiveBone.VisualParent;
            }

            return false;
        }
    }
}
