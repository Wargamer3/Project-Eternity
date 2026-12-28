using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An arm or a leg of a climber: its three joints, and where its last one goes, in the coordinates of the model.
    public sealed class ClimbLimb
    {
        public readonly bool IsLeft;
        private readonly int Upper;
        private readonly int Lower;
        private readonly int End;
        private readonly IReadOnlyList<NodeInstance> ListNodes;

        public ClimbLimb(IReadOnlyList<NodeInstance> ListNodes, bool IsLeft, string UpperName, string LowerName, string EndName)
        {
            this.ListNodes = ListNodes;
            this.IsLeft = IsLeft;
            string Side = "Right";
            if (IsLeft)
            {
                Side = "Left";
            }

            Upper = SeatMotion.Find(ListNodes, Side + UpperName);
            Lower = SeatMotion.Find(ListNodes, Side + LowerName);
            End = SeatMotion.Find(ListNodes, Side + EndName);
        }

        public bool HasJoints()
        {
            return Upper >= 0 && Lower >= 0 && End >= 0;
        }

        public Vector3 GetEnd()
        {
            return ListNodes[End].ModelMatrix.Translation;
        }

        // How far the root of the limb has to move for its end to get there without being stretched.
        public Vector3 GetShift(Vector3 Target, float LongestShare)
        {
            Vector3 Root = ListNodes[Upper].ModelMatrix.Translation;
            Vector3 Middle = ListNodes[Lower].ModelMatrix.Translation;
            float LongestReach = (Vector3.Distance(Root, Middle) + Vector3.Distance(Middle, GetEnd())) * LongestShare;
            Vector3 Way = Target - Root;
            float Distance = Way.Length();
            if (Distance <= LongestReach)
            {
                return Vector3.Zero;
            }

            return Way * ((Distance - LongestReach) / Distance);
        }

        // Which way its middle joint is from its root.
        public Vector3 GetBend()
        {
            return Vector3.Normalize(ListNodes[Lower].ModelMatrix.Translation - ListNodes[Upper].ModelMatrix.Translation);
        }

        // EndRotation: how the hand or the foot is turned then.
        public void Place(ArmatureInstance Armature, Vector3 Target, Quaternion EndRotation, Vector3 Bend)
        {
            FootPlant.PlaceLimb(Armature, ListNodes, Upper, Lower, End, Target, EndRotation, Bend);
        }

        // The hand or the foot keeps the side it faces. Bend: which way its middle joint goes, or zero for the way it already does.
        public void Place(ArmatureInstance Armature, Vector3 Target, Vector3 Bend)
        {
            Vector3 Scale;
            Quaternion Rotation;
            Vector3 Translation;
            if (Matrix4x4.Decompose(ListNodes[End].ModelMatrix, out Scale, out Rotation, out Translation))
            {
                FootPlant.PlaceLimb(Armature, ListNodes, Upper, Lower, End, Target, Rotation, Bend);
            }
        }
    }
}
