using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bones of a hand that holds a handle, in the coordinates of the model: where the handle lies in its palm, and its fingers around it.
    public sealed class HandleHand
    {
        // From the wrist to the knuckles of the hand that the distances below were measured on, in meters. The ones of another hand follow its size.
        private const float MeasuredPalm = .10987182f;
        // From the bones of the palm and of a finger to their skin.
        private const float PalmThickness = .013f;
        private const float FingerThickness = .0085f;
        // How far the first joints bend around a handle, which leaves it that far under the knuckles for each of its thickness.
        private const float KnuckleShare = .6f;
        private const int Phalanges = 3;
        private const float SmallestShare = .001f;
        // How far a joint bends at the most, in radians.
        private const float LargestBend = 1.85f;
        // The end of the thumb is on the fingers, that many times their thickness from the handle.
        private const float ThumbLayers = 2.6f;
        // How long its last bone is next to the one before it, and how straight it stays.
        private const float ThumbTipShare = .85f;
        private const float ThumbStretch = .95f;
        // It goes as far as this part of the way from the first finger to the last one.
        private const float ThumbCrossing = .6f;
        // How much of its way along the handle a finger keeps when it closes.
        private const float LargestSlant = .3f;

        private readonly IReadOnlyList<NodeInstance> ListNodes;
        private readonly float PalmSide;
        private readonly int Wrist;
        private readonly int Knuckle;
        private readonly int IndexKnuckle;
        private readonly int PinkyKnuckle;
        // From the knuckles to the tips, one finger after the other, then the thumb.
        private readonly List<int> ListPhalanx;
        // How the closed fingers are turned from the bone before them. They open from there.
        private readonly List<Quaternion> ListClosed;

        public HandleHand(ArmatureInstance Armature, bool IsLeft)
        {
            ListNodes = Armature.LogicalNodes;
            string Side = "Right";
            PalmSide = -1f;
            if (IsLeft)
            {
                Side = "Left";
                PalmSide = 1f;
            }

            Wrist = SeatMotion.Find(ListNodes, Side + "Hand");
            Knuckle = SeatMotion.Find(ListNodes, Side + "HandMiddle1");
            IndexKnuckle = SeatMotion.Find(ListNodes, Side + "HandIndex1");
            PinkyKnuckle = SeatMotion.Find(ListNodes, Side + "HandPinky1");
            ListPhalanx = new List<int>();
            ListClosed = new List<Quaternion>();
            foreach (string FingerName in new List<string> { "Index", "Middle", "Ring", "Pinky", "Thumb" })
            {
                for (int P = 1; P <= Phalanges; P++)
                {
                    ListPhalanx.Add(SeatMotion.Find(ListNodes, Side + "Hand" + FingerName + P));
                }
            }
        }

        public bool HasPalm()
        {
            return Wrist >= 0 && Knuckle >= 0 && IndexKnuckle >= 0 && PinkyKnuckle >= 0;
        }

        public bool HasFingers()
        {
            return HasPalm() && !ListPhalanx.Contains(-1);
        }

        // How large the hand is next to the measured one, with a meter as long as in the model.
        public float GetMeterLength()
        {
            return Vector3.Distance(GetPlace(Wrist), GetPlace(Knuckle)) / MeasuredPalm;
        }

        // Where the middle of a handle that thick lies: against the palm, under the knuckles.
        public Vector3 GetHandlePlace(float HandleRadius)
        {
            float Meter = GetMeterLength();
            return GetPlace(Knuckle) - GetForward() * GetHandleSetback(HandleRadius, Meter) + GetPalm() * GetHandleDepth(HandleRadius, Meter);
        }

        // From the wrist to the handle, along the hand.
        public float GetHandleReach(float HandleRadius)
        {
            float Meter = GetMeterLength();
            return MeasuredPalm * Meter - GetHandleSetback(HandleRadius, Meter);
        }

        // From the bones of the palm to the middle of the handle.
        public float GetHandleDepth(float HandleRadius)
        {
            return GetHandleDepth(HandleRadius, GetMeterLength());
        }

        private static float GetHandleDepth(float HandleRadius, float Meter)
        {
            return HandleRadius + PalmThickness * Meter;
        }

        private static float GetHandleSetback(float HandleRadius, float Meter)
        {
            return GetHandleDepth(HandleRadius, Meter) * KnuckleShare;
        }

        // Finds how the fingers close around a handle, from the pose they have. HandleWay: along it.
        public void FindClosedFingers(Vector3 HandlePlace, Vector3 HandleWay, float HandleRadius)
        {
            float Meter = GetMeterLength();
            // Around the handle, from the knuckles over it to the palm.
            Vector3 Curl = HandleWay;
            if (Vector3.Dot(Vector3.Cross(HandleWay, GetForward()), GetPalm()) < 0f)
            {
                Curl = -HandleWay;
            }

            ListClosed.Clear();
            int Thumb = ListPhalanx.Count - Phalanges;
            for (int F = 0; F < Thumb; F += Phalanges)
            {
                CloseFinger(F, HandlePlace, Curl, HandleRadius + FingerThickness * Meter);
            }

            CloseThumb(Thumb, HandlePlace, HandleWay, HandleRadius + FingerThickness * ThumbLayers * Meter);
        }

        // Each phalanx goes past the handle as close as its skin lets it, starting where the one before it ends.
        private void CloseFinger(int Finger, Vector3 HandlePlace, Vector3 Curl, float Distance)
        {
            Matrix4x4 Parent = ListNodes[ListPhalanx[Finger]].VisualParent.ModelMatrix;
            Quaternion ParentRotation = GetRotation(Parent);
            Vector3 Joint = GetPlace(ListPhalanx[Finger]);
            Vector3 Before = GetForward();
            Vector3 Way = Before;
            for (int P = 0; P < Phalanges; P++)
            {
                NodeInstance Bone = ListNodes[ListPhalanx[Finger + P]];
                Quaternion Local = GetRotation(Bone.LocalMatrix);
                Quaternion Shown = Quaternion.Normalize(ParentRotation * Local);
                Vector3 Length = Vector3.Zero;
                if (P + 1 < Phalanges)
                {
                    // To the next joint, as this bone holds it.
                    Length = Vector3.Transform(ListNodes[ListPhalanx[Finger + P + 1]].LocalMatrix.Translation * GetScale(Bone), Shown);
                    Way = Vector3.Normalize(Length);
                }
                else
                {
                    // The last one has no joint at its end: it is as straight on its bone as the one before it.
                    Way = Vector3.Normalize(Vector3.Transform(Vector3.Transform(Way, Quaternion.Inverse(ParentRotation)), Shown));
                }

                Vector3 Wanted = GetWayAround(Joint, Way, Before, HandlePlace, Curl, Distance);
                Quaternion Closed = Quaternion.Normalize(FootPlant.FromTo(Way, Wanted) * Shown);
                Length = Wanted * Length.Length();
                Way = Wanted;
                ListClosed.Add(Quaternion.Normalize(Quaternion.Inverse(ParentRotation) * Closed));
                ParentRotation = Closed;
                Joint += Length;
                Before = Way;
            }
        }

        // The thumb crosses the closed fingers. Its first bone is in the palm, and stays as it is.
        private void CloseThumb(int Thumb, Vector3 HandlePlace, Vector3 HandleWay, float Distance)
        {
            NodeInstance First = ListNodes[ListPhalanx[Thumb]];
            NodeInstance Second = ListNodes[ListPhalanx[Thumb + 1]];
            Vector3 Joint = GetPlace(ListPhalanx[Thumb + 1]);
            Vector3 Length = GetPlace(ListPhalanx[Thumb + 2]) - Joint;
            float SecondLength = Length.Length();
            float LastLength = SecondLength * ThumbTipShare;

            // Over the first finger, on the side of the palm. From there it goes toward the last one, until the thumb is stretched.
            Vector3 Knuckles = GetPlace(PinkyKnuckle) - GetPlace(IndexKnuckle);
            Vector3 Crossing = HandleWay;
            if (Vector3.Dot(HandleWay, Knuckles) < 0f)
            {
                Crossing = -HandleWay;
            }

            Vector3 Outward = GetPalm();
            Outward = Vector3.Normalize(Outward - HandleWay * Vector3.Dot(Outward, HandleWay));
            Vector3 Start = HandlePlace + HandleWay * Vector3.Dot(GetPlace(IndexKnuckle) - HandlePlace, HandleWay) + Outward * Distance;
            float Along = Vector3.Dot(Joint - Start, Crossing);
            float Aside = (Joint - Start - Crossing * Along).Length();
            float Stretched = (SecondLength + LastLength) * ThumbStretch;
            Along += MathF.Sqrt(MathF.Max(0f, Stretched * Stretched - Aside * Aside));
            Vector3 End = Start + Crossing * Math.Clamp(Along, 0f, Knuckles.Length() * ThumbCrossing);

            // Its joint is farther from the handle than both its ends.
            Vector3 Reach = End - Joint;
            float ReachLength = MathF.Min(Reach.Length(), Stretched);
            Reach = Vector3.Normalize(Reach);
            Vector3 Bulge = Vector3.Normalize(Outward - Reach * Vector3.Dot(Outward, Reach));
            float Cos = Math.Clamp((SecondLength * SecondLength + ReachLength * ReachLength - LastLength * LastLength) / (2f * SecondLength * ReachLength), -1f, 1f);
            Vector3 SecondWay = Reach * Cos + Bulge * MathF.Sqrt(1f - Cos * Cos);
            Vector3 LastWay = Vector3.Normalize(Reach * ReachLength - SecondWay * SecondLength);

            Quaternion FirstRotation = GetRotation(First.ModelMatrix);
            Quaternion SecondShown = GetRotation(Second.ModelMatrix);
            Quaternion SecondClosed = Quaternion.Normalize(FootPlant.FromTo(Length, SecondWay) * SecondShown);
            Quaternion LastShown = Quaternion.Normalize(SecondClosed * GetRotation(ListNodes[ListPhalanx[Thumb + 2]].LocalMatrix));
            Vector3 LastStraight = Vector3.Transform(Vector3.Transform(Length, Quaternion.Inverse(SecondShown)), LastShown);
            Quaternion LastClosed = Quaternion.Normalize(FootPlant.FromTo(LastStraight, LastWay) * LastShown);
            ListClosed.Add(GetRotation(First.LocalMatrix));
            ListClosed.Add(Quaternion.Normalize(Quaternion.Inverse(FirstRotation) * SecondClosed));
            ListClosed.Add(Quaternion.Normalize(Quaternion.Inverse(SecondClosed) * LastClosed));
        }

        // The way from a joint that touches a circle around the handle, no farther from the way before it than a joint bends.
        private static Vector3 GetWayAround(Vector3 Joint, Vector3 Way, Vector3 Before, Vector3 HandlePlace, Vector3 Curl, float Distance)
        {
            float Slant = Math.Clamp(Vector3.Dot(Way, Curl), -LargestSlant, LargestSlant);
            Vector3 ToHandle = HandlePlace - Joint;
            ToHandle -= Curl * Vector3.Dot(ToHandle, Curl);
            float Away = ToHandle.Length();
            // Against the handle or in it, the finger goes along its side.
            float Angle = MathF.PI * .5f;
            if (Away > Distance)
            {
                Angle = MathF.Asin(Distance / Away);
            }

            Vector3 Around = TurnAbout(ToHandle / Away, Curl, -Angle);
            Vector3 Straight = Before - Curl * Vector3.Dot(Before, Curl);
            Straight = Vector3.Normalize(Straight);
            float Bend = MathF.Atan2(Vector3.Dot(Vector3.Cross(Straight, Around), Curl), Vector3.Dot(Straight, Around));
            // Past half a turn it is still a bend, and a finger doesn't bend back.
            if (Bend < -MathF.PI * .5f)
            {
                Bend += MathF.PI * 2f;
            }

            Around = TurnAbout(Straight, Curl, Math.Clamp(Bend, 0f, LargestBend));
            return Around * MathF.Sqrt(1f - Slant * Slant) + Curl * Slant;
        }

        // Way is at a right angle to the axis.
        private static Vector3 TurnAbout(Vector3 Way, Vector3 Axis, float Angle)
        {
            return Way * MathF.Cos(Angle) + Vector3.Cross(Axis, Way) * MathF.Sin(Angle);
        }

        // Share: 0 leaves the fingers as the animation has them, 1 closes them as they were found.
        public void CloseFingers(float Share)
        {
            if (Share < SmallestShare)
            {
                return;
            }

            for (int P = 0; P < ListClosed.Count; P++)
            {
                NodeInstance Bone = ListNodes[ListPhalanx[P]];
                Matrix4x4 Pose = Bone.LocalMatrix;
                Vector3 Scale;
                Quaternion Rotation;
                Vector3 Position;
                Matrix4x4.Decompose(Pose, out Scale, out Rotation, out Position);
                Rotation = Quaternion.Normalize(Quaternion.Slerp(Rotation, ListClosed[P], Share));
                Bone.LocalMatrix = Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Rotation) * Matrix4x4.CreateTranslation(Position);
            }
        }

        public Vector3 GetForward()
        {
            return Vector3.Normalize(GetPlace(Knuckle) - GetPlace(Wrist));
        }

        // Out of the palm.
        public Vector3 GetPalm()
        {
            Vector3 Across = GetPlace(IndexKnuckle) - GetPlace(PinkyKnuckle);
            return Vector3.Normalize(Vector3.Cross(GetForward(), Across)) * PalmSide;
        }

        private static Vector3 GetScale(NodeInstance Bone)
        {
            Vector3 Scale;
            Matrix4x4.Decompose(Bone.ModelMatrix, out Scale, out _, out _);
            return Scale;
        }

        private Vector3 GetPlace(int Bone)
        {
            return ListNodes[Bone].ModelMatrix.Translation;
        }

        private static Quaternion GetRotation(Matrix4x4 Pose)
        {
            Quaternion Rotation;
            Matrix4x4.Decompose(Pose, out _, out Rotation, out _);
            return Rotation;
        }
    }
}
