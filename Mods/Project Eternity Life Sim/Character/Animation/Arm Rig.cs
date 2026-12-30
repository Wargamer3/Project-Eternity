using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The arms and the legs of a human skeleton, put elsewhere than where a clip has them, as on a wall.
    public sealed class ArmRig
    {
        public sealed class Limb
        {
            public int Upper;
            public int Lower;
            public int End;
            public Matrix4x4 EndPose;
        }

        public sealed class Finger
        {
            public int Node;
            public Matrix4x4 Rest;
        }

        // Its directions and the middle of its palm are in the space of the hand.
        public sealed class Hand
        {
            public Limb Arm;
            public Vector3 Forward;
            public Vector3 Palm;
            public Vector3 Pad;
            public readonly List<Finger> ListFinger;

            public Hand()
            {
                ListFinger = new List<Finger>();
            }
        }

        public const int LeftSide = 0;
        public const int RightSide = 1;

        public readonly ArmatureInstance Armature;
        // The left one first.
        public readonly List<Hand> ListHand;
        public readonly List<Limb> ListLeg;
        public readonly int Hips;
        public readonly int Spine;
        private readonly IReadOnlyList<NodeInstance> ListNode;
        private readonly bool[] ArrayPosed;

        public ArmRig(ArmatureInstance Armature)
        {
            this.Armature = Armature;
            ListNode = Armature.LogicalNodes;
            ListHand = new List<Hand>();
            ListLeg = new List<Limb>();
            ArrayPosed = new bool[ListNode.Count];
            Hips = SeatMotion.Find(ListNode, "Hips");
            Spine = SeatMotion.Find(ListNode, "Spine1");
            if (HasLimbs())
            {
                ReadLimbs();
            }
        }

        // False for a body without the skeleton of a human.
        public bool IsReady()
        {
            return ListHand.Count > 0;
        }

        public Matrix4x4 GetPose(int Bone)
        {
            return ListNode[Bone].ModelMatrix;
        }

        // How far the wrist gets from the shoulder.
        public float GetReach(Limb Arm)
        {
            Vector3 Elbow = GetPose(Arm.Lower).Translation;
            return Vector3.Distance(GetPose(Arm.Upper).Translation, Elbow) + Vector3.Distance(Elbow, GetPose(Arm.End).Translation);
        }

        public void MoveHips(Vector3 Offset)
        {
            Matrix4x4 Pelvis = GetPose(Hips);
            Pelvis.Translation += Offset;
            ListNode[Hips].ModelMatrix = Pelvis;
            SettleChildren(Hips);
        }

        public void TurnSpine(Quaternion Turn)
        {
            Matrix4x4 Chest = GetPose(Spine);
            Write(Spine, Chest, Turn, Chest.Translation);
            SettleChildren(Spine);
        }

        // Elbow: the way the middle joint is wanted from the line of the limb, that much of it.
        public void PlaceArm(Limb Arm, Vector3 Wrist, Vector3 Elbow, Quaternion Swing, float Share)
        {
            Matrix4x4 WristPose = GetPose(Arm.End);
            Vector3 Guide = GetElbowGuide(GetPose(Arm.Upper).Translation, GetPose(Arm.Lower).Translation, Wrist, Elbow, Share);
            PlaceLimb(Arm, Wrist, Guide, WristPose, Swing);
        }

        public void PlaceLimb(Limb PlacedLimb, Vector3 Target, Vector3 Pole, Matrix4x4 EndPose, Quaternion EndSwing)
        {
            Matrix4x4 Upper = GetPose(PlacedLimb.Upper);
            Matrix4x4 Lower = GetPose(PlacedLimb.Lower);
            Matrix4x4 End = GetPose(PlacedLimb.End);
            if (!FootPlant.Solve(Upper.Translation, Lower.Translation, End.Translation, Target, Pole, out Vector3 Middle, out Vector3 Tip))
            {
                return;
            }

            Write(PlacedLimb.Upper, Upper, FootPlant.FromTo(Lower.Translation - Upper.Translation, Middle - Upper.Translation), Upper.Translation);
            Write(PlacedLimb.Lower, Lower, FootPlant.FromTo(End.Translation - Lower.Translation, Tip - Middle), Middle);
            Write(PlacedLimb.End, EndPose, EndSwing, Tip);
            Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
            ArrayPosed[PlacedLimb.Upper] = true;
            ArrayPosed[PlacedLimb.Lower] = true;
            ArrayPosed[PlacedLimb.End] = true;
            FootPlant.SettleChildren(Armature, ListNode, ArrayPosed);
        }

        public void OpenFingers(Hand OpenHand, float Share)
        {
            foreach (Finger OpenFinger in OpenHand.ListFinger)
            {
                ListNode[OpenFinger.Node].LocalMatrix = SeatMotion.Blend(ListNode[OpenFinger.Node].LocalMatrix, OpenFinger.Rest, Share);
            }
        }

        public static Quaternion GetRotation(Matrix4x4 Pose)
        {
            Matrix4x4.Decompose(Pose, out Vector3 Scale, out Quaternion Rotation, out Vector3 Position);
            return Rotation;
        }

        // What brings the first direction to where it is wanted, and the second one as close to its own as it can be.
        public static Quaternion GetTurn(Vector3 First, Vector3 Second, Vector3 WantedFirst, Vector3 WantedSecond)
        {
            Quaternion Align = FootPlant.FromTo(First, WantedFirst);
            Vector3 Aligned = Vector3.Transform(Second, Align);
            float Along = Vector3.Dot(Aligned, WantedSecond) - Vector3.Dot(Aligned, WantedFirst) * Vector3.Dot(WantedSecond, WantedFirst);
            float Roll = MathF.Atan2(Vector3.Dot(WantedFirst, Vector3.Cross(Aligned, WantedSecond)), Along);
            return Quaternion.Normalize(Quaternion.CreateFromAxisAngle(WantedFirst, Roll) * Align);
        }

        private static Vector3 GetElbowGuide(Vector3 Shoulder, Vector3 Elbow, Vector3 Wrist, Vector3 Wanted, float Share)
        {
            Vector3 Axis = Vector3.Normalize(Wrist - Shoulder);
            Vector3 Natural = Elbow - Shoulder;
            Natural -= Axis * Vector3.Dot(Natural, Axis);
            Wanted -= Axis * Vector3.Dot(Wanted, Axis);
            if (Natural.LengthSquared() < .0001f || Wanted.LengthSquared() < .0001f)
            {
                return Wanted;
            }

            Natural = Vector3.Normalize(Natural);
            Wanted = Vector3.Normalize(Wanted);
            float Angle = MathF.Atan2(Vector3.Dot(Axis, Vector3.Cross(Natural, Wanted)), Vector3.Dot(Natural, Wanted));
            return Vector3.Transform(Natural, Quaternion.CreateFromAxisAngle(Axis, Angle * Share));
        }

        private void Write(int Bone, Matrix4x4 Source, Quaternion Swing, Vector3 Position)
        {
            Matrix4x4.Decompose(Source, out Vector3 Scale, out Quaternion Rotation, out Vector3 Previous);
            FootPlant.Write(Armature, ListNode[Bone].Name, Scale, Quaternion.Normalize(Swing * Rotation), Position);
        }

        private void SettleChildren(int Bone)
        {
            Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
            ArrayPosed[Bone] = true;
            FootPlant.SettleChildren(Armature, ListNode, ArrayPosed);
        }

        private bool HasLimbs()
        {
            if (Hips < 0 || Spine < 0)
            {
                return false;
            }

            foreach (string Side in new List<string> { "Left", "Right" })
            {
                foreach (string Bone in new List<string> { "Arm", "ForeArm", "Hand", "HandMiddle1", "HandIndex1", "HandPinky1", "UpLeg", "Leg", "Foot" })
                {
                    if (SeatMotion.Find(ListNode, Side + Bone) < 0)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // From the pose the body was modelled in, which it leaves for the one it had.
        private void ReadLimbs()
        {
            List<Matrix4x4> ListSaved = new List<Matrix4x4>();
            foreach (NodeInstance PoseNode in ListNode)
            {
                ListSaved.Add(PoseNode.LocalMatrix);
            }

            Armature.SetPoseTransforms();
            foreach (string Side in new List<string> { "Left", "Right" })
            {
                ListHand.Add(ReadHand(Side));
                ListLeg.Add(FindLimb(Side + "UpLeg", Side + "Leg", Side + "Foot"));
            }

            for (int N = 0; N < ListNode.Count; N++)
            {
                ListNode[N].LocalMatrix = ListSaved[N];
            }
        }

        private Limb FindLimb(string Upper, string Lower, string End)
        {
            return new Limb { Upper = SeatMotion.Find(ListNode, Upper), Lower = SeatMotion.Find(ListNode, Lower), End = SeatMotion.Find(ListNode, End) };
        }

        private Hand ReadHand(string Side)
        {
            Hand ReadHand = new Hand();
            ReadHand.Arm = FindLimb(Side + "Arm", Side + "ForeArm", Side + "Hand");
            Matrix4x4 Wrist = GetPose(ReadHand.Arm.End);
            Quaternion FromBody = Quaternion.Inverse(GetRotation(Wrist));
            Vector3 Forward = GetPose(SeatMotion.Find(ListNode, Side + "HandMiddle1")).Translation - Wrist.Translation;
            Vector3 Radial = GetPose(SeatMotion.Find(ListNode, Side + "HandIndex1")).Translation - GetPose(SeatMotion.Find(ListNode, Side + "HandPinky1")).Translation;
            Vector3 Palm = Vector3.Normalize(Vector3.Cross(Radial, Forward));
            if (Side == "Left")
            {
                Palm = -Palm;
            }

            ReadHand.Forward = Vector3.Normalize(Vector3.Transform(Forward, FromBody));
            ReadHand.Palm = Vector3.Transform(Palm, FromBody);
            ReadHand.Pad = ReadHand.Forward * Forward.Length() * .5f + ReadHand.Palm * Forward.Length() * .08f;
            for (int N = 0; N < ListNode.Count; N++)
            {
                if (ListNode[N].Name.Contains(Side + "Hand") && N != ReadHand.Arm.End)
                {
                    ReadHand.ListFinger.Add(new Finger { Node = N, Rest = ListNode[N].LocalMatrix });
                }
            }

            return ReadHand;
        }
    }
}
