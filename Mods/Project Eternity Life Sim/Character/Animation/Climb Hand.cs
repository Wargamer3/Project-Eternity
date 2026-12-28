using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bones of a hand of a climber, in the coordinates of the model: it turns to what it holds (ClimbGrasp), and bends its fingers over it.
    public sealed class ClimbHand
    {
        private const int Phalanges = 3;
        // How much more each phalanx is bent than the one before it, in radians.
        private const float NextBend = .16f;

        private readonly IReadOnlyList<NodeInstance> ListNodes;
        private readonly float PalmSide;
        private readonly int Wrist;
        private readonly int Knuckle;
        private readonly int IndexKnuckle;
        private readonly int PinkyKnuckle;
        // Of the four fingers, from the knuckles to their tips.
        private readonly List<int> ListPhalanx;

        public ClimbHand(IReadOnlyList<NodeInstance> ListNodes, bool IsLeft)
        {
            this.ListNodes = ListNodes;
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
            foreach (string FingerName in new List<string> { "Index", "Middle", "Ring", "Pinky" })
            {
                for (int P = 1; P <= Phalanges; P++)
                {
                    ListPhalanx.Add(SeatMotion.Find(ListNodes, Side + "Hand" + FingerName + P));
                }
            }
        }

        public bool HasFingers()
        {
            return Wrist >= 0 && Knuckle >= 0 && IndexKnuckle >= 0 && PinkyKnuckle >= 0 && !ListPhalanx.Contains(-1);
        }

        // From the wrist to the knuckles.
        public float GetPalmLength()
        {
            return Vector3.Distance(GetPlace(Wrist), GetPlace(Knuckle));
        }

        // How the hand is turned for its palm to face that way, that much of it.
        public Quaternion GetRotation(Vector3 Forward, Vector3 Palm, float Share)
        {
            Quaternion Rotation = GetRotation(Wrist);
            Quaternion Turn = Quaternion.CreateFromRotationMatrix(Matrix4x4.Transpose(GetFrame(GetForward(), GetPalm())) * GetFrame(Forward, Palm));
            return Quaternion.Normalize(Quaternion.Slerp(Rotation, Quaternion.Normalize(Turn * Rotation), Share));
        }

        // Bend: from the palm to the first phalanges.
        public void BendFingers(ArmatureInstance Armature, float Bend, float Share)
        {
            Vector3 Forward = GetForward();
            Vector3 Palm = GetPalm();
            bool[] ArrayPosed = new bool[ListNodes.Count];
            for (int P = 0; P < Phalanges; P++)
            {
                float Angle = Bend + NextBend * P;
                Vector3 Wanted = Forward * MathF.Cos(Angle) + Palm * MathF.Sin(Angle);
                Array.Clear(ArrayPosed, 0, ArrayPosed.Length);
                for (int F = P; F < ListPhalanx.Count; F += Phalanges)
                {
                    int Bone = ListPhalanx[F];
                    Vector3 Shown = GetPhalanxWay(F, P);
                    Quaternion Rotation = GetRotation(Bone);
                    Quaternion Turned = Quaternion.Normalize(FootPlant.FromTo(Shown, Wanted) * Rotation);
                    Matrix4x4 Pose = ListNodes[Bone].ModelMatrix;
                    Vector3 Scale;
                    Matrix4x4.Decompose(Pose, out Scale, out _, out _);
                    ListNodes[Bone].ModelMatrix = Matrix4x4.CreateScale(Scale) * Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Rotation, Turned, Share)) * Matrix4x4.CreateTranslation(Pose.Translation);
                    ArrayPosed[Bone] = true;
                }

                FootPlant.SettleChildren(Armature, ListNodes, ArrayPosed);
            }
        }

        // Which way the phalanx goes. The last one has no joint at its end: it goes on as the one before it does, bent as much from it as it is in the clip.
        private Vector3 GetPhalanxWay(int Finger, int Phalanx)
        {
            if (Phalanx + 1 < Phalanges)
            {
                return Vector3.Normalize(GetPlace(ListPhalanx[Finger + 1]) - GetPlace(ListPhalanx[Finger]));
            }

            Quaternion Bent = GetRotation(ListPhalanx[Finger]) * Quaternion.Inverse(GetRotation(ListPhalanx[Finger - 1]));
            return Vector3.Normalize(Vector3.Transform(GetPlace(ListPhalanx[Finger]) - GetPlace(ListPhalanx[Finger - 1]), Bent));
        }

        private Vector3 GetForward()
        {
            return Vector3.Normalize(GetPlace(Knuckle) - GetPlace(Wrist));
        }

        private Vector3 GetPalm()
        {
            Vector3 Forward = GetForward();
            Vector3 Across = GetPlace(IndexKnuckle) - GetPlace(PinkyKnuckle);
            return Vector3.Normalize(Vector3.Cross(Forward, Across)) * PalmSide;
        }

        // Both are at a right angle.
        private static Matrix4x4 GetFrame(Vector3 Forward, Vector3 Palm)
        {
            Vector3 Across = Vector3.Cross(Forward, Palm);
            return new Matrix4x4(Forward.X, Forward.Y, Forward.Z, 0f, Palm.X, Palm.Y, Palm.Z, 0f, Across.X, Across.Y, Across.Z, 0f, 0f, 0f, 0f, 1f);
        }

        private Vector3 GetPlace(int Bone)
        {
            return ListNodes[Bone].ModelMatrix.Translation;
        }

        private Quaternion GetRotation(int Bone)
        {
            Quaternion Rotation;
            Matrix4x4.Decompose(ListNodes[Bone].ModelMatrix, out _, out Rotation, out _);
            return Rotation;
        }
    }
}
