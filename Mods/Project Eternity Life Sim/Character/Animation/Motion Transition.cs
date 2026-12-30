using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The pose a body had when its motion changed in a fight, eased into the motion that follows, so the body doesn't snap from one clip to the next or to the side
    // it turned to.
    public sealed class MotionTransition
    {
        private readonly ArmatureInstance Armature;
        private float DurationSeconds;
        private readonly List<Matrix4x4> ListPose;
        private readonly int Hips;
        private readonly Matrix4x4 LeftHips;
        private readonly Matrix4x4 HipsToParent;
        private float TurnBackRadians;
        private float ElapsedSeconds;

        // Whether the body was seen on its way.
        public bool HasStarted { get; private set; }

        // TurnBackRadians: from the side the body faces now back to the one it faced in the pose it leaves.
        public MotionTransition(ArmatureInstance Armature, float TurnBackRadians, float DurationSeconds)
        {
            this.Armature = Armature;
            this.DurationSeconds = DurationSeconds;
            this.TurnBackRadians = TurnBackRadians;
            ListPose = new List<Matrix4x4>(Armature.LogicalNodes.Count);
            foreach (NodeInstance Bone in Armature.LogicalNodes)
            {
                ListPose.Add(Bone.LocalMatrix);
            }

            Hips = SeatMotion.Find(Armature.LogicalNodes, "Hips");
            if (Hips >= 0)
            {
                LeftHips = Armature.LogicalNodes[Hips].ModelMatrix;
                Matrix4x4.Invert(Armature.LogicalNodes[Hips].VisualParent.ModelMatrix, out HipsToParent);
            }
        }

        // Another motion takes the place of the first before the body was seen on its way: it still comes from the pose the body was seen in.
        public void Redirect(float TurnBackRadians, float DurationSeconds)
        {
            this.TurnBackRadians = TurnBackRadians;
            this.DurationSeconds = DurationSeconds;
        }

        // A motion longer to get to than most, as one that turns the body over.
        public void SetDuration(float DurationSeconds)
        {
            this.DurationSeconds = DurationSeconds;
        }

        public bool IsOver()
        {
            return ElapsedSeconds >= DurationSeconds;
        }

        // Poses the body between the pose it left and the one its new motion just gave it.
        public void PoseBody(float Seconds)
        {
            if (!HasStarted)
            {
                HasStarted = true;
                if (Hips >= 0 && TurnBackRadians != 0f)
                {
                    ListPose[Hips] = LeftHips * Matrix4x4.CreateRotationY(TurnBackRadians) * HipsToParent;
                }
            }

            ElapsedSeconds += Seconds;
            if (IsOver())
            {
                return;
            }

            float Weight = MathHelper.SmoothStep(0f, 1f, ElapsedSeconds / DurationSeconds);
            IReadOnlyList<NodeInstance> ListBone = Armature.LogicalNodes;
            for (int B = 0; B < ListBone.Count; B++)
            {
                NodeInstance Bone = ListBone[B];
                Bone.LocalMatrix = FootPlant.BlendPose(ListPose[B], Bone.LocalMatrix, Weight);
            }
        }
    }
}
