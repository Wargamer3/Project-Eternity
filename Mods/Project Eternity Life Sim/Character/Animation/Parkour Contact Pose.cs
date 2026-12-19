using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ParkourContactPose
    {
        private const float EntryEnd = .12f;
        private readonly ArmatureInstance Armature;
        private readonly Matrix4x4[] ArrayEntry;

        public ParkourContactPose(ArmatureInstance Armature)
        {
            this.Armature = Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            ArrayEntry = new Matrix4x4[ListNodes.Count];
            for (int N = 0; N < ListNodes.Count; N++)
            {
                ArrayEntry[N] = ListNodes[N].LocalMatrix;
            }
        }

        public void ApplyEntry(ArmatureInstance CurrentArmature, float Progress)
        {
            if (CurrentArmature != Armature || Progress >= EntryEnd)
            {
                return;
            }

            float Weight = MathHelper.SmoothStep(0f, 1f, Progress / EntryEnd);
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            for (int N = 0; N < ListNodes.Count; N++)
            {
                NodeInstance Bone = ListNodes[N];
                Armature.SetLocalMatrix(Bone.Name, FootPlant.BlendPose(ArrayEntry[N], Bone.LocalMatrix, Weight));
            }
        }
    }
}
