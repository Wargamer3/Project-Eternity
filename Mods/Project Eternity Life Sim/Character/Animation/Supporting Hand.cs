using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Brings the left hand of a body to the handle that its right hand holds.
    public sealed class SupportingHand
    {
        // Between the places where two hands hold a handle at the least, and from the lower one to the end of it, in meters.
        private const float ClosestHands = .095f;
        private const float HandleEnd = .04f;
        private const int WristSteps = 9;

        // The rig whose bones these are.
        private ArmatureInstance Rig;
        private readonly List<NodeInstance> ListForeArmChild;
        private int Hand;
        private int Middle;
        private int Index;
        private int Pinky;
        private int Upper;
        private int Lower;

        public SupportingHand()
        {
            ListForeArmChild = new List<NodeInstance>();
        }

        // The hand goes to the closest place on the handle, no farther than that from the right one. Share: 0 leaves the arm where it is.
        public void Hold(LifeSimModel Body, WeaponVisual Visual, float FarthestHands, float Share)
        {
            if (!Visual.HasReadModel(Body.GetRenderResources()))
            {
                return;
            }

            ArmatureInstance Armature = Body.Armature;
            ReadRig(Armature);
            HandleHand HoldingHand = Body.GetHandleHand(true);
            float Meter = Body.GetHandleHand(false).GetMeterLength();
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Matrix4x4 Weapon = Visual.AttachmentWorld(Body, Microsoft.Xna.Framework.Matrix.Identity).ToNumerics();
            Vector3 Shaft = Vector3.Normalize(new Vector3(Weapon.M21, Weapon.M22, Weapon.M23));
            float RightAlong = Visual.GetHeldHeight(Body) * Visual.Scale;
            float Lowest = Visual.GetHandle(Body.GetRenderResources()).Lowest * Visual.Scale + HandleEnd * Meter;
            float Along = Vector3.Dot(HoldingHand.GetHandlePlace(0f) - Weapon.Translation, Shaft);
            Along = MathF.Min(MathF.Max(Along, MathF.Max(Lowest, RightAlong - FarthestHands * Meter)), RightAlong - ClosestHands * Meter);
            Vector3 Grip = Weapon.Translation + Shaft * Along;
            float HandleRadius = Visual.GetHandleRadius(Body, Along / Visual.Scale);
            float HandleReach = HoldingHand.GetHandleReach(HandleRadius);
            float HandleDepth = HoldingHand.GetHandleDepth(HandleRadius);

            Matrix4x4 HandPose = ListNodes[Hand].ModelMatrix;
            Vector3 Forward = Vector3.Normalize(ListNodes[Middle].ModelMatrix.Translation - HandPose.Translation);
            Vector3 Radial = ListNodes[Index].ModelMatrix.Translation - ListNodes[Pinky].ModelMatrix.Translation;
            Radial = Vector3.Normalize(Radial - Forward * Vector3.Dot(Radial, Forward));
            // The thumb is up the shaft or down it, whichever is closer.
            if (Vector3.Dot(Radial, Shaft) < 0f)
            {
                Shaft = -Shaft;
            }

            Quaternion Swing = FootPlant.FromTo(Radial, Shaft);
            Vector3 AlignedForward = Vector3.Transform(Forward, Swing);
            Vector3 DesiredForward = AlignedForward;
            Matrix4x4 UpperPose = ListNodes[Upper].ModelMatrix;
            Matrix4x4 LowerPose = ListNodes[Lower].ModelMatrix;
            Vector3 Elbow = LowerPose.Translation;
            Vector3 Wrist = HandPose.Translation;
            for (int S = 0; S < WristSteps; S++)
            {
                Vector3 DesiredAcross = Vector3.Cross(-DesiredForward, Shaft);
                Vector3 Target = Grip - DesiredForward * HandleReach + DesiredAcross * HandleDepth;
                Target = Vector3.Lerp(HandPose.Translation, Target, Share);
                if (!FootPlant.Solve(UpperPose.Translation, LowerPose.Translation, HandPose.Translation, Target, out Elbow, out Wrist))
                {
                    return;
                }

                Elbow = GuideElbow(UpperPose.Translation, Elbow, Wrist, Shaft, Share);
                if (S + 1 < WristSteps)
                {
                    Vector3 Natural = Wrist - Elbow;
                    Natural = Vector3.Normalize(Natural - Shaft * Vector3.Dot(Natural, Shaft));
                    DesiredForward = Vector3.Normalize(Vector3.Lerp(DesiredForward, Natural, .55f));
                }
            }

            float Roll = MathF.Atan2(Vector3.Dot(Shaft, Vector3.Cross(AlignedForward, DesiredForward)), Vector3.Dot(AlignedForward, DesiredForward));
            Swing = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Shaft, Roll) * Swing);
            PlaceJoint(ListNodes[Upper].Name, UpperPose, FootPlant.FromTo(LowerPose.Translation - UpperPose.Translation, Elbow - UpperPose.Translation), UpperPose.Translation);
            PlaceJoint(ListNodes[Lower].Name, LowerPose, FootPlant.FromTo(HandPose.Translation - LowerPose.Translation, Wrist - Elbow), Elbow);
            PlaceJoint(ListNodes[Hand].Name, HandPose, Quaternion.Slerp(Quaternion.Identity, Swing, Share), Wrist);
            foreach (NodeInstance ForeArmChild in ListForeArmChild)
            {
                ForeArmChild.LocalMatrix = ForeArmChild.LocalMatrix;
            }
        }

        private void ReadRig(ArmatureInstance Armature)
        {
            if (Rig == Armature)
            {
                return;
            }

            Rig = Armature;
            IReadOnlyList<NodeInstance> ListNodes = Armature.LogicalNodes;
            Hand = SeatMotion.Find(ListNodes, "LeftHand");
            Middle = SeatMotion.Find(ListNodes, "LeftHandMiddle1");
            Index = SeatMotion.Find(ListNodes, "LeftHandIndex1");
            Pinky = SeatMotion.Find(ListNodes, "LeftHandPinky1");
            Upper = SeatMotion.Find(ListNodes, "LeftArm");
            Lower = SeatMotion.Find(ListNodes, "LeftForeArm");
            ListForeArmChild.Clear();
            foreach (NodeInstance ArmatureNode in ListNodes)
            {
                if (ArmatureNode == ListNodes[Lower] || ArmatureNode == ListNodes[Hand])
                {
                    continue;
                }

                NodeInstance Parent = ArmatureNode.VisualParent;
                while (Parent != null && Parent != ListNodes[Upper])
                {
                    Parent = Parent.VisualParent;
                }

                if (Parent != null)
                {
                    ListForeArmChild.Add(ArmatureNode);
                }
            }
        }

        // Turns the elbow around the line from the shoulder to the wrist, which eases the bend of the wrist without changing how long the arm is.
        private static Vector3 GuideElbow(Vector3 Shoulder, Vector3 Elbow, Vector3 Wrist, Vector3 Shaft, float Share)
        {
            Vector3 Forearm = Wrist - Elbow;
            float Parallel = Vector3.Dot(Forearm, Shaft);
            float Limit = Forearm.Length() * .40f;
            if (MathF.Abs(Parallel) <= Limit)
            {
                return Elbow;
            }

            Vector3 Axis = Vector3.Normalize(Wrist - Shoulder);
            Vector3 Center = Shoulder + Axis * Vector3.Dot(Elbow - Shoulder, Axis);
            Vector3 Offset = Elbow - Center;
            float Radius = Offset.Length();
            Vector3 Along = Shaft - Axis * Vector3.Dot(Shaft, Axis);
            float Projection = Along.Length();
            if (Radius < .0001f || Projection < .0001f)
            {
                return Elbow;
            }

            Along /= Projection;
            Vector3 Across = Vector3.Cross(Axis, Along);
            if (Vector3.Dot(Offset, Across) < 0f)
            {
                Across = -Across;
            }

            float DesiredParallel = Math.Clamp(Parallel, -Limit, Limit);
            float Cos = Math.Clamp((Vector3.Dot(Wrist - Center, Shaft) - DesiredParallel) / (Radius * Projection), -1f, 1f);
            Vector3 Guided = Along * Cos + Across * MathF.Sqrt(MathF.Max(0f, 1f - Cos * Cos));
            Vector3 Direction = Vector3.Normalize(Vector3.Lerp(Offset / Radius, Guided, Share));
            return Center + Direction * Radius;
        }

        private void PlaceJoint(string Name, Matrix4x4 Source, Quaternion Swing, Vector3 Position)
        {
            Vector3 Scale;
            Quaternion Rotation;
            Matrix4x4.Decompose(Source, out Scale, out Rotation, out _);
            FootPlant.Write(Rig, Name, Scale, Quaternion.Normalize(Swing * Rotation), Position);
        }
    }
}
