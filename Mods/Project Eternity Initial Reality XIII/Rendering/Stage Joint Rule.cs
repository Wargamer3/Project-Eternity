using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// What one joint does while a character moves, that no animation says: stay between others, turn with one, look at one. Links change its numbers.
    /// </summary>
    public sealed class StageJointRule
    {
        private const int MoveKind = 0;
        private const int SizeKind = 1;
        private const int RollKind = 3;
        private const int BendKind = 4;
        private const int BetweenKind = 5;
        private const int MixedKind = 6;
        // The numbers that the links change: three for a place, two for a bend and one for a roll, three for a size.
        private const int FirstPlaceNumber = 0;
        private const int FirstBendNumber = 6;
        private const int RollNumber = 8;
        private const int FirstSizeNumber = 10;
        private const int ChangedNumberCount = 13;

        private readonly int Kind;
        // Four by four.
        private readonly Vector4[] ArrayRow;
        private readonly int[] ArrayOtherIndex;
        private readonly List<StageJointSource> ListSource;
        private readonly List<StageJointLink> ListLink;
        // The joint it follows a part of the way; null without one.
        private readonly StageWatchedJoint Followed;
        private readonly float WholeShare;
        // What the links say now.
        private readonly float[] ArrayChangedNumber;
        private readonly bool[] ArrayIsChanged;
        public readonly int JointIndex;

        public StageJointRule(JsonNode Settings, StageJointTree Tree, StageWatchedJoint[] ArrayWatched)
        {
            Kind = StageClothesSettings.GetWhole(Settings, "Kind");
            JointIndex = Tree.GetIndex(StageClothesSettings.GetText(Settings, "Joint"));
            float[] ArrayNumber = StageVfxCurve.ReadNumbers(Settings["Numbers"]);
            ArrayRow = new Vector4[ArrayNumber.Length / 4];
            for (int R = 0; R < ArrayRow.Length; R++)
            {
                ArrayRow[R] = new Vector4(ArrayNumber[R * 4], ArrayNumber[R * 4 + 1], ArrayNumber[R * 4 + 2], ArrayNumber[R * 4 + 3]);
            }

            ListSource = new List<StageJointSource>();
            if (Settings["Sources"] != null)
            {
                foreach (JsonNode SourceSettings in Settings["Sources"].AsArray())
                {
                    StageJointSource Source = new StageJointSource(SourceSettings, Tree);
                    ListSource.Add(Source);
                    WholeShare += Source.Share;
                }
            }

            ArrayOtherIndex = new int[0];
            if (Settings["Joints"] != null)
            {
                JsonArray ListOtherName = Settings["Joints"].AsArray();
                ArrayOtherIndex = new int[ListOtherName.Count];
                for (int J = 0; J < ArrayOtherIndex.Length; J++)
                {
                    ArrayOtherIndex[J] = Tree.GetIndex(ListOtherName[J].GetValue<string>());
                }
            }

            if (Settings["Followed"] != null)
            {
                Followed = ArrayWatched[StageClothesSettings.GetWhole(Settings, "Followed")];
            }

            ListLink = new List<StageJointLink>();
            if (Settings["Links"] != null)
            {
                foreach (JsonNode LinkSettings in Settings["Links"].AsArray())
                {
                    ListLink.Add(new StageJointLink(LinkSettings, ArrayWatched));
                }
            }

            ArrayChangedNumber = new float[ChangedNumberCount];
            ArrayIsChanged = new bool[ChangedNumberCount];
        }

        /// <summary>
        /// Moves its joint. The rules before it already moved theirs.
        /// </summary>
        public void ApplyTo(StageJointPose Pose)
        {
            foreach (StageJointLink NumberLink in ListLink)
            {
                ArrayChangedNumber[NumberLink.RuleNumber] = NumberLink.GetValue(Pose);
                ArrayIsChanged[NumberLink.RuleNumber] = true;
            }

            switch (Kind)
            {
                case MoveKind:
                    Vector3 Way = Vector3.Transform(GetNumbers(FirstPlaceNumber, ArrayRow[0]), GetTurn(ArrayRow[2]));
                    Pose.SetModelPlace(JointIndex, Pose.GetSpot(ArrayOtherIndex[0], GetPlace(ArrayRow[1]) + Way));
                    break;

                case SizeKind:
                    Pose.ArraySize[JointIndex] = GetNumbers(FirstSizeNumber, ArrayRow[0]);
                    break;

                case RollKind:
                    RollJoint(Pose);
                    break;

                case BendKind:
                    Vector3 Bend = GetNumbers(FirstBendNumber, Vector4.Zero);
                    Pose.SetModelTurn(JointIndex, Pose.GetModelTurn(ArrayOtherIndex[3]) * GetTurn(ArrayRow[0]) * new StageJointBend(Bend.X, Bend.Y, Bend.Z).GetTurn());
                    break;

                case BetweenKind:
                    Vector3 Place = Vector3.Zero;
                    foreach (StageJointSource Source in ListSource)
                    {
                        Place += Source.GetPlace(Pose) * (Source.Share / WholeShare);
                    }

                    Pose.SetModelPlace(JointIndex, Place);
                    break;

                case MixedKind:
                    MixTurns(Pose);
                    break;

                default:
                    LookAtJoint(Pose);
                    break;
            }
        }

        private void RollJoint(StageJointPose Pose)
        {
            Quaternion Turn = Pose.GetModelTurn(ArrayOtherIndex[0]) * GetTurn(ArrayRow[0]);
            if (Followed != null)
            {
                Turn *= Followed.GetBend(Pose).GetPartOfBend(ArrayRow[2].Y);
            }

            Pose.SetModelTurn(JointIndex, Turn * new StageJointBend(0, 0, GetNumber(RollNumber, ArrayRow[2].W)).GetTurn());
        }

        private void MixTurns(StageJointPose Pose)
        {
            Quaternion FirstTurn = ListSource[0].GetTurn(Pose);
            Quaternion MixedTurn = FirstTurn * ListSource[0].Share;
            for (int S = 1; S < ListSource.Count; S++)
            {
                Quaternion NextTurn = ListSource[S].GetTurn(Pose);
                float Share = ListSource[S].Share;
                if (Quaternion.Dot(NextTurn, FirstTurn) < 0)
                {
                    Share = -Share;
                }

                MixedTurn += NextTurn * Share;
            }

            Pose.SetModelTurn(JointIndex, Quaternion.Normalize(MixedTurn) * GetTurn(ArrayRow[0]));
        }

        // One axis of the joint goes to another joint, and a second one as near as it can to a third.
        private void LookAtJoint(StageJointPose Pose)
        {
            Vector3 Place = Pose.GetModelPlace(JointIndex);
            Vector3 Forward = Vector3.Normalize(Pose.GetSpot(ArrayOtherIndex[0], GetPlace(ArrayRow[4])) - Place);
            Vector3 Up = GetPlace(ArrayRow[2]);
            Vector3 Side = Vector3.Transform(Up, Pose.GetHolderTurn(JointIndex));
            if (ArrayOtherIndex[1] >= 0)
            {
                Side = Pose.GetSpot(ArrayOtherIndex[1], GetPlace(ArrayRow[5])) - Place;
            }

            Side = Vector3.Normalize(Side - Forward * Vector3.Dot(Side, Forward));
            // The turn that brings the axes of the joint on these two.
            Quaternion FromAxes = GetTurn(GetPlace(ArrayRow[1]), Up);
            Pose.SetModelTurn(JointIndex, GetTurn(Forward, Side) * Quaternion.Conjugate(FromAxes));
        }

        // The turn whose first axis goes one way, and whose third one goes as near as it can to another.
        private static Quaternion GetTurn(Vector3 First, Vector3 Third)
        {
            Vector3 X = Vector3.Normalize(First);
            Vector3 Y = Vector3.Normalize(Vector3.Cross(Third, X));
            Vector3 Z = Vector3.Cross(X, Y);
            return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new Matrix4x4(X.X, X.Y, X.Z, 0, Y.X, Y.Y, Y.Z, 0, Z.X, Z.Y, Z.Z, 0, 0, 0, 0, 1)));
        }

        private float GetNumber(int NumberIndex, float WrittenNumber)
        {
            if (ArrayIsChanged[NumberIndex])
            {
                return ArrayChangedNumber[NumberIndex];
            }

            return WrittenNumber;
        }

        private Vector3 GetNumbers(int FirstNumberIndex, Vector4 Written)
        {
            return new Vector3(GetNumber(FirstNumberIndex, Written.X), GetNumber(FirstNumberIndex + 1, Written.Y), GetNumber(FirstNumberIndex + 2, Written.Z));
        }

        private static Vector3 GetPlace(Vector4 Row)
        {
            return new Vector3(Row.X, Row.Y, Row.Z);
        }

        private static Quaternion GetTurn(Vector4 Row)
        {
            return new Quaternion(Row.X, Row.Y, Row.Z, Row.W);
        }
    }
}
