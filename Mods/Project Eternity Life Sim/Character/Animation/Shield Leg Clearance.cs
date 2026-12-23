using System;
using System.Collections.Generic;
using System.Numerics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Keeps the shield in front of a leg that comes up against it, as in a lunge or a kneel. The forearm strapped behind the shield rolls so the lower edge
    // tips out, and the upper arm lifts the shield away from a knee the roll does not clear.
    public sealed class ShieldLegClearance
    {
        // The heater shield in metres from its own origin: X along the forearm, Y up and Z out of its face. It narrows to a point at the bottom.
        private const float ShieldCenterX = .074f;
        private const float ShieldHalfWidth = .322f;
        private const float ShieldBottomY = -.513f;
        private const float ShieldTaperHeight = .5f;
        private const float ShieldBackZ = .145f;
        private const float LegRadius = .10f;
        private const float RollFadeHeight = .2f;
        private const float LargestRoll = .6f;
        private const float LargestPush = .3f;

        // How far along the thigh, then along the shin, the leg is checked.
        private readonly List<float> ListLegShare;
        private readonly List<int> ListLegNode;
        private readonly List<NodeInstance> ListArmChildren;
        private ArmatureInstance Rig;
        private int UpperArmNode;
        private int ForearmNode;
        private int HandNode;
        private float Roll;
        private float Push;

        public ShieldLegClearance()
        {
            ListLegShare = new List<float> { .6f, .75f, .9f, 1f, 1.15f, 1.3f, 1.5f };
            ListLegNode = new List<int>();
            ListArmChildren = new List<NodeInstance>();
        }

        public void PoseArm(PlayerCharacter Owner, float Seconds, float Weight)
        {
            GltfModel Body = Owner.Animation.BodyModel;
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            if (Rig != Body.Armature)
            {
                FindNodes(Body.Armature);
            }

            Matrix4x4 Shield = Owner.Combat.CarriedShieldVisual().AttachmentWorld(Body, Microsoft.Xna.Framework.Matrix.Identity).ToNumerics();
            Vector3 Wrist = ListNodes[HandNode].ModelMatrix.Translation;
            Matrix4x4 UpperArm = ListNodes[UpperArmNode].ModelMatrix;
            Matrix4x4 Forearm = ListNodes[ForearmNode].ModelMatrix;
            Vector3 Axis = Vector3.Normalize(Wrist - Forearm.Translation);
            if (Vector3.Dot(Axis, Vector3.TransformNormal(Vector3.UnitX, Shield)) > 0f)
            {
                Axis = -Axis;
            }

            // Quick enough to stay ahead of a knee that rises 3 cm a frame.
            float Ease = 1f - MathF.Exp(-Seconds * 70f);
            Roll += (MathF.Min(GetNeededRoll(ListNodes, Shield, Wrist), LargestRoll) - Roll) * Ease;
            Quaternion Turn = Quaternion.CreateFromAxisAngle(Axis, Roll * Weight);
            Matrix4x4 TurnedShield = Shield * Matrix4x4.CreateTranslation(-Wrist) * Matrix4x4.CreateFromQuaternion(Turn) * Matrix4x4.CreateTranslation(Wrist);
            Push += (MathF.Min(GetNeededPush(ListNodes, TurnedShield), LargestPush) - Push) * Ease;
            if (Roll < .001f && Push < .001f)
            {
                return;
            }

            Vector3 Elbow = GetPushedElbow(UpperArm.Translation, Forearm.Translation, Vector3.TransformNormal(Vector3.UnitZ, TurnedShield) * (Push * Weight));
            TurnJoint(ListNodes[UpperArmNode].Name, UpperArm, FootPlant.FromTo(Forearm.Translation - UpperArm.Translation, Elbow - UpperArm.Translation), UpperArm.Translation);
            TurnJoint(ListNodes[ForearmNode].Name, Forearm, Turn, Elbow);
            foreach (NodeInstance ArmChild in ListArmChildren)
            {
                Rig.SetLocalMatrix(ArmChild.Name, ArmChild.LocalMatrix);
            }
        }

        private void TurnJoint(string Name, Matrix4x4 Source, Quaternion Turn, Vector3 NewPosition)
        {
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Position;
            Matrix4x4.Decompose(Source, out Scale, out Rotation, out Position);
            FootPlant.Write(Rig, Name, Scale, Quaternion.Normalize(Turn * Rotation), NewPosition);
        }

        // The elbow stays at its distance from the shoulder, so it goes further than the push to move the shield by that much.
        private static Vector3 GetPushedElbow(Vector3 Shoulder, Vector3 Elbow, Vector3 Push)
        {
            float Length = Vector3.Distance(Shoulder, Elbow);
            float PushLengthSquared = Push.LengthSquared();
            if (PushLengthSquared < .0000001f)
            {
                return Elbow;
            }

            Vector3 PushedElbow = Elbow;
            float Reach = 1f;
            for (int I = 0; I < 4; I++)
            {
                PushedElbow = Shoulder + Vector3.Normalize(Elbow + Push * Reach - Shoulder) * Length;
                Reach = MathF.Min(2.5f, Reach + 1f - Vector3.Dot(PushedElbow - Elbow, Push) / PushLengthSquared);
            }

            return PushedElbow;
        }

        private float GetNeededRoll(IReadOnlyList<NodeInstance> ListNodes, Matrix4x4 Shield, Vector3 Wrist)
        {
            Matrix4x4 ToShield;
            Matrix4x4.Invert(Shield, out ToShield);
            Vector3 ShieldWrist = Vector3.Transform(Wrist, ToShield);
            float NeededRoll = 0f;
            for (int L = 0; L < ListLegNode.Count; L += 3)
            {
                foreach (float LegShare in ListLegShare)
                {
                    NeededRoll = MathF.Max(NeededRoll, GetClearingRoll(Vector3.Transform(GetLegPoint(ListNodes, L, LegShare), ToShield), ShieldWrist));
                }
            }

            return NeededRoll;
        }

        // The metres the shield still has to move out of its face to pass in front of both legs.
        private float GetNeededPush(IReadOnlyList<NodeInstance> ListNodes, Matrix4x4 Shield)
        {
            Matrix4x4 ToShield;
            Matrix4x4.Invert(Shield, out ToShield);
            float NeededPush = 0f;
            for (int L = 0; L < ListLegNode.Count; L += 3)
            {
                foreach (float LegShare in ListLegShare)
                {
                    Vector3 LegPoint = Vector3.Transform(GetLegPoint(ListNodes, L, LegShare), ToShield);
                    NeededPush = MathF.Max(NeededPush, (LegPoint.Z + LegRadius - ShieldBackZ) * GetOverlap(LegPoint));
                }
            }

            return NeededPush;
        }

        private Vector3 GetLegPoint(IReadOnlyList<NodeInstance> ListNodes, int HipIndex, float LegShare)
        {
            Vector3 Knee = ListNodes[ListLegNode[HipIndex + 1]].ModelMatrix.Translation;
            if (LegShare > 1f)
            {
                return Vector3.Lerp(Knee, ListNodes[ListLegNode[HipIndex + 2]].ModelMatrix.Translation, LegShare - 1f);
            }

            return Vector3.Lerp(ListNodes[ListLegNode[HipIndex]].ModelMatrix.Translation, Knee, LegShare);
        }

        // 1 when the leg is behind or through the shield, down to 0 when it passes beside or under it.
        private static float GetOverlap(Vector3 LegPoint)
        {
            float Width = ShieldHalfWidth * Math.Clamp((LegPoint.Y - ShieldBottomY) / ShieldTaperHeight, 0f, 1f);
            return SeatMotion.Smooth((Width + LegRadius - MathF.Abs(LegPoint.X - ShieldCenterX)) / LegRadius);
        }

        // The roll around the forearm that brings the back of the shield in front of the leg. All positions are in the shield's own space.
        // It fades out as the leg comes up to the forearm, where only the push moves the shield away from it.
        private static float GetClearingRoll(Vector3 LegPoint, Vector3 Wrist)
        {
            float Below = Wrist.Y - LegPoint.Y;
            if (Below <= 0f)
            {
                return 0f;
            }

            float InFront = LegPoint.Z - Wrist.Z;
            float Distance = MathF.Sqrt(Below * Below + InFront * InFront);
            float Clearance = ShieldBackZ - LegRadius - Wrist.Z;
            if (Distance <= MathF.Abs(Clearance))
            {
                return 0f;
            }

            float ClearingRoll = MathF.Acos(Clearance / Distance) - MathF.Atan2(Below, InFront);
            return MathF.Max(0f, ClearingRoll) * GetOverlap(LegPoint) * SeatMotion.Smooth(Below / RollFadeHeight);
        }

        private void FindNodes(ArmatureInstance Armature)
        {
            Rig = Armature;
            Roll = 0f;
            Push = 0f;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            UpperArmNode = SeatMotion.Find(ListNodes, "LeftArm");
            ForearmNode = SeatMotion.Find(ListNodes, "LeftForeArm");
            HandNode = SeatMotion.Find(ListNodes, "LeftHand");
            ListLegNode.Clear();
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                ListLegNode.Add(SeatMotion.Find(ListNodes, Side + "UpLeg"));
                ListLegNode.Add(SeatMotion.Find(ListNodes, Side + "Leg"));
                ListLegNode.Add(SeatMotion.Find(ListNodes, Side + "Foot"));
            }

            ListArmChildren.Clear();
            foreach (NodeInstance ArmatureNode in ListNodes)
            {
                if (ArmatureNode == ListNodes[ForearmNode])
                {
                    continue;
                }

                NodeInstance Parent = ArmatureNode.VisualParent;
                while (Parent != null && Parent != ListNodes[UpperArmNode])
                {
                    Parent = Parent.VisualParent;
                }

                if (Parent != null)
                {
                    ListArmChildren.Add(ArmatureNode);
                }
            }
        }
    }
}
