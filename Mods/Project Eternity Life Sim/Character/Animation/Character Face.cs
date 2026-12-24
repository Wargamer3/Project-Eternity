using System;
using System.Collections.Generic;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The face of a body whose model has the shapes for it: the eyes blink by themselves, the mouth follows what the character says, and an expression moves the
    /// whole face.
    /// </summary>
    public sealed class CharacterFace
    {
        private const string LeftLidName = "BlinkL";
        private const string RightLidName = "BlinkR";
        private const string OpenMouthName = "A";
        private const string RoundMouthName = "O";
        private const string WideMouthName = "E";
        public const string LeftJoyName = "JoyL";
        public const string RightJoyName = "JoyR";
        public const string LeftWideEyeName = "WideL";
        public const string RightWideEyeName = "WideR";
        public const string LowLookName = "LookDown";
        public const string RaisedBrowName = "BrowUp";
        public const string AngryBrowName = "BrowAngry";
        public const string SadBrowName = "BrowSad";
        public const string SmileName = "Smile";
        public const string FrownName = "Frown";
        private static readonly List<string> ListShapeName = new List<string>
        {
            LeftLidName, RightLidName, OpenMouthName, RoundMouthName, WideMouthName, LeftJoyName, RightJoyName, LeftWideEyeName, RightWideEyeName, LowLookName,
            RaisedBrowName, AngryBrowName, SadBrowName, SmileName, FrownName
        };
        // How far the mouth goes toward each shape while it speaks.
        private const float OpenMouthPart = .75f;
        private const float RoundMouthPart = .8f;
        private const float WideMouthPart = .7f;
        private const float MouthMoveSeconds = .09f;
        // An expression takes that long to come over a face at rest, and as long to leave it.
        private const float ExpressionMoveSeconds = .18f;
        // The lids take that long to close, and as long to open again; they stay closed in between.
        private const float LidMoveSeconds = .085f;
        private const float ClosedLidSeconds = .06f;
        private const float ShortestLookSeconds = 1.6f;
        private const float LongestLookSeconds = 5.5f;

        private readonly LifeSimModel Body;
        private readonly NamedMorphMesh FaceMesh;
        private readonly int LeftLidIndex;
        private readonly int RightLidIndex;
        private readonly int OpenMouthIndex;
        private readonly int RoundMouthIndex;
        private readonly int WideMouthIndex;
        private readonly float[] ArrayWeight;
        private readonly Random BlinkDelay;
        private float SecondsUntilBlink;
        private float ClosedLidPart;
        private CharacterExpression ShownExpression;
        private float ShownExpressionPart;

        public CharacterFace(LifeSimModel Body, NamedMorphMesh FaceMesh)
        {
            this.Body = Body;
            this.FaceMesh = FaceMesh;
            LeftLidIndex = FaceMesh.ListTargetName.IndexOf(LeftLidName);
            RightLidIndex = FaceMesh.ListTargetName.IndexOf(RightLidName);
            OpenMouthIndex = FaceMesh.ListTargetName.IndexOf(OpenMouthName);
            RoundMouthIndex = FaceMesh.ListTargetName.IndexOf(RoundMouthName);
            WideMouthIndex = FaceMesh.ListTargetName.IndexOf(WideMouthName);
            ArrayWeight = new float[FaceMesh.ListTargetName.Count];
            BlinkDelay = new Random();
            SecondsUntilBlink = GetLookSeconds();
            ShownExpression = new CharacterExpression(SceneDialoguePage.Expressions.Neutral);
        }

        // The mesh of a body that has every shape of a face. Null for a body without a face to move.
        public static NamedMorphMesh GetFaceMesh(LifeSimModel Body)
        {
            foreach (NamedMorphMesh MorphMesh in Body.ListNamedMorphMesh)
            {
                if (HasEveryShape(MorphMesh))
                {
                    return MorphMesh;
                }
            }

            return null;
        }

        private static bool HasEveryShape(NamedMorphMesh MorphMesh)
        {
            foreach (string ShapeName in ListShapeName)
            {
                if (!MorphMesh.ListTargetName.Contains(ShapeName))
                {
                    return false;
                }
            }

            return true;
        }

        // Shapes the face over the pose the body just took, that many seconds after the last time.
        public void Pose(float Seconds, VoiceMouthMovement.MouthShapes MouthShape, SceneDialoguePage.Expressions Expression, bool EyesClosed)
        {
            PoseLids(Seconds, EyesClosed);
            PoseExpression(Seconds, Expression);
            PoseMouth(Seconds, MouthShape);
            Body.SetMorphWeights(FaceMesh, ArrayWeight);
        }

        private void PoseLids(float Seconds, bool EyesClosed)
        {
            SecondsUntilBlink -= Seconds;
            if (SecondsUntilBlink <= -LidMoveSeconds - ClosedLidSeconds)
            {
                SecondsUntilBlink = GetLookSeconds();
            }

            float LidPart = 0f;
            if (EyesClosed || SecondsUntilBlink <= 0f)
            {
                LidPart = 1f;
            }

            ClosedLidPart = MoveToward(ClosedLidPart, LidPart, Seconds / LidMoveSeconds);
        }

        // The face goes back to rest between two expressions, so their shapes never mix.
        private void PoseExpression(float Seconds, SceneDialoguePage.Expressions Expression)
        {
            float WantedPart = 1f;
            if (ShownExpression.Expression != Expression || Expression == SceneDialoguePage.Expressions.Neutral)
            {
                WantedPart = 0f;
            }

            ShownExpressionPart = MoveToward(ShownExpressionPart, WantedPart, Seconds / ExpressionMoveSeconds);
            foreach (KeyValuePair<string, float> ShownShape in ShownExpression.DicPartByShapeName)
            {
                ArrayWeight[FaceMesh.ListTargetName.IndexOf(ShownShape.Key)] = ShownShape.Value * ShownExpressionPart;
            }

            foreach (KeyValuePair<string, float> ShownLidShape in ShownExpression.DicPartByLidShapeName)
            {
                ArrayWeight[FaceMesh.ListTargetName.IndexOf(ShownLidShape.Key)] = ShownLidShape.Value * ShownExpressionPart * (1f - ClosedLidPart);
            }

            float ShownLidPart = Math.Max(ClosedLidPart, ShownExpression.ClosedLidPart * ShownExpressionPart);
            ArrayWeight[LeftLidIndex] = ShownLidPart;
            ArrayWeight[RightLidIndex] = ShownLidPart;
            if (ShownExpressionPart == 0f && ShownExpression.Expression != Expression)
            {
                ShownExpression = new CharacterExpression(Expression);
            }
        }

        private void PoseMouth(float Seconds, VoiceMouthMovement.MouthShapes MouthShape)
        {
            float OpenPart = 0f;
            float RoundPart = 0f;
            float WidePart = 0f;
            switch (MouthShape)
            {
                case VoiceMouthMovement.MouthShapes.Open:
                    OpenPart = OpenMouthPart;
                    break;

                case VoiceMouthMovement.MouthShapes.Round:
                    RoundPart = RoundMouthPart;
                    break;

                case VoiceMouthMovement.MouthShapes.HalfOpen:
                    WidePart = WideMouthPart;
                    break;

                case VoiceMouthMovement.MouthShapes.AtRest:
                    RoundPart = ShownExpression.RoundMouthPart * ShownExpressionPart;
                    break;
            }

            float LargestMove = Seconds / MouthMoveSeconds;
            ArrayWeight[OpenMouthIndex] = MoveToward(ArrayWeight[OpenMouthIndex], OpenPart, LargestMove);
            ArrayWeight[RoundMouthIndex] = MoveToward(ArrayWeight[RoundMouthIndex], RoundPart, LargestMove);
            ArrayWeight[WideMouthIndex] = MoveToward(ArrayWeight[WideMouthIndex], WidePart, LargestMove);
        }

        private static float MoveToward(float Part, float WantedPart, float LargestMove)
        {
            return Part + Math.Clamp(WantedPart - Part, -LargestMove, LargestMove);
        }

        private float GetLookSeconds()
        {
            return ShortestLookSeconds + Convert.ToSingle(BlinkDelay.NextDouble()) * (LongestLookSeconds - ShortestLookSeconds);
        }
    }
}
