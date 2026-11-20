using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class FenceVaultPose
    {
        readonly List<Matrix4x4> ListEntry;
        readonly List<string> ListSides;

        public FenceVaultPose(PlayerCharacter Owner)
        {
            ListEntry = new List<Matrix4x4>();
            ListSides = new List<string>
            { "Left", "Right" };
            if (Owner.Animation.BodyModel == null)
            {
                return;
            }
        
            foreach (NodeInstance Node in Owner.Animation.BodyModel.Armature.LogicalNodes)
            {
                ListEntry.Add(Node.LocalMatrix);
            }
        }

        public static float GetHandSpread(PlayerCharacter Owner)
        {
            if (Owner.Animation.BodyModel == null)
            {
                return 6f;
            }
        
            IReadOnlyList<NodeInstance> ListNodes = Owner.Animation.BodyModel.Armature.LogicalNodes;
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Microsoft.Xna.Framework.Vector3.Zero));
            Vector3 Left = Vector3.Transform(ListNodes[SeatMotion.Find(ListNodes, "LeftArm")].ModelMatrix.Translation, World);
            Vector3 Right = Vector3.Transform(ListNodes[SeatMotion.Find(ListNodes, "RightArm")].ModelMatrix.Translation, World);
            return Vector3.Distance(Left, Right) * .75f;
        }

        public void ApplyEntry(PlayerCharacter Owner)
        {
            float Progress = Owner.Movement.Parkour.AnimationProgress;
            if (Progress >= .12f || Owner.Movement.TraversalEquipment.Stored)
            {
                return;
            }
        
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            if (ListEntry.Count != ListNodes.Count)
            {
                return;
            }
        
            float Weight = SeatMotion.Smooth(Progress / .12f);
            for (int N = 0; N < ListNodes.Count; N++)
            {
                Armature.SetLocalMatrix(ListNodes[N].Name, SeatMotion.Blend(ListEntry[N], ListNodes[N].LocalMatrix, Weight));
            }
        }

        public void ClearFeet(PlayerCharacter Owner)
        {
            ArmatureInstance Armature = Owner.Animation.BodyModel.Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Matrix4x4 World = FootPlant.ToNumerics(Owner.Rendering.GetBodyWorld(Microsoft.Xna.Framework.Vector3.Zero));
            Matrix4x4 Inverse;
            Matrix4x4.Invert(World, out Inverse);
            Microsoft.Xna.Framework.Vector3 Position = ChunkOrigin.ModelWorld(Owner.Position, Microsoft.Xna.Framework.Vector3.Zero);
            Vector3 Rail = new Vector3(Position.X, Position.Y, Position.Z) + Owner.Movement.BodyPhysics.GetParkourSupportOffset(Owner);
            foreach (string Side in ListSides)
            {
                Matrix4x4 Foot = ListNodes[SeatMotion.Find(ListNodes, Side + "Foot")].ModelMatrix;
                Vector3 FootWorld = Vector3.Transform(Foot.Translation, World);
                Vector3 ToeWorld = Vector3.Transform(ListNodes[SeatMotion.Find(ListNodes, Side + "ToeBase")].ModelMatrix.Translation, World);
                float Distance = MathF.Min(MathF.Abs(Vector3.Dot(FootWorld - Rail, Owner.Movement.Parkour.LedgeNormal)), MathF.Abs(Vector3.Dot(ToeWorld - Rail, Owner.Movement.Parkour.LedgeNormal)));
                float Weight = 1f - SeatMotion.Smooth((Distance - Owner.Movement.Parkour.FenceHalfDepth - 2f) / 5f);
                // Let the approach foot finish loading before lifting it over the rail.
                Weight *= SeatMotion.Smooth((Owner.Movement.Parkour.AnimationProgress - .12f) / .10f);
                float Lift = MathF.Max(0f, Rail.Y + 2f - MathF.Min(FootWorld.Y, ToeWorld.Y)) * Weight;
                if (Lift <= .0001f)
                {
                    continue;
                }
        
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Translation;
                Matrix4x4.Decompose(Foot, out Scale, out Rotation, out Translation);
                Vector3 Target = Translation + Vector3.TransformNormal(Vector3.UnitY * Lift, Inverse);
                SeatMotion.PlaceLimb(Armature, ListNodes, Side + "UpLeg", Side + "Leg", Side + "Foot", Target, Rotation);
            }
        }
    }
}
