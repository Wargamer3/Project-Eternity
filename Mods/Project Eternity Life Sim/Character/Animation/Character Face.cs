using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The face of a body whose model has the shapes for it: the eyes blink, the mouth says the sounds of what the character says, an expression moves the whole face and
    /// the eyes turn to what the character looks at.
    /// </summary>
    public sealed class CharacterFace
    {
        private const string LeftLidName = "BlinkL";
        private const string RightLidName = "BlinkR";
        private const string OpenMouthName = "A";
        private const string RoundMouthName = "O";
        private const string WideMouthName = "E";
        private const string LeftLookName = "LookLeft";
        private const string RightLookName = "LookRight";
        private const string HighLookName = "LookUp";
        private const string LowLookName = "LookDown";
        public const string LeftJoyName = "JoyL";
        public const string RightJoyName = "JoyR";
        public const string LeftWideEyeName = "WideL";
        public const string RightWideEyeName = "WideR";
        public const string RaisedBrowName = "BrowUp";
        public const string AngryBrowName = "BrowAngry";
        public const string SadBrowName = "BrowSad";
        public const string SmileName = "Smile";
        public const string FrownName = "Frown";
        private static readonly List<string> ListShapeName = new List<string>
        {
            LeftLidName, RightLidName, OpenMouthName, RoundMouthName, WideMouthName, LeftLookName, RightLookName, HighLookName, LowLookName, LeftJoyName, RightJoyName,
            LeftWideEyeName, RightWideEyeName, RaisedBrowName, AngryBrowName, SadBrowName, SmileName, FrownName
        };
        // In its own life, a face takes that long to go all the way to a shape: the lids close and open in as long.
        private const float ShapeMoveSeconds = .085f;
        private const float ClosedLidSeconds = .06f;
        private const float ShortestLookSeconds = 1.6f;
        private const float LongestLookSeconds = 5.5f;
        // The furthest the eyes turn, in degrees: a whole shape. Beyond it, some of these eyes only show their white.
        private const float LargestLookAngle = 25f;

        private readonly LifeSimModel Body;
        private readonly NamedMorphMesh FaceMesh;
        // Null for a body without a human skeleton.
        private readonly HeadDirection Direction;
        private readonly Dictionary<string, int> DicIndexByShapeName;
        private readonly float[] ArrayWeight;
        private readonly float[] ArrayWantedWeight;
        // The face of the character outside of the scenes.
        private readonly SceneFacePose OwnPose;
        private readonly Random BlinkDelay;
        private float SecondsUntilBlink;

        public CharacterFace(LifeSimModel Body, NamedMorphMesh FaceMesh)
        {
            this.Body = Body;
            this.FaceMesh = FaceMesh;
            Direction = HeadDirection.Read(Body);
            DicIndexByShapeName = new Dictionary<string, int>();
            foreach (string ShapeName in ListShapeName)
            {
                DicIndexByShapeName.Add(ShapeName, FaceMesh.ListTargetName.IndexOf(ShapeName));
            }

            ArrayWeight = new float[FaceMesh.ListTargetName.Count];
            ArrayWantedWeight = new float[FaceMesh.ListTargetName.Count];
            OwnPose = new SceneFacePose();
            BlinkDelay = new Random();
            SecondsUntilBlink = GetLookSeconds();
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

        // Shapes the face of a character in its own life over the pose the body just took, that many seconds after the last time. Speech: null for someone who says nothing.
        public void PoseLife(float Seconds, SpeechBubble Speech, bool EyesClosed)
        {
            OwnPose.Rest();
            if (Speech != null)
            {
                Speech.Say(OwnPose);
            }

            FindWantedWeights(OwnPose, GetClosedLidPart(Seconds, EyesClosed), Vector2.Zero);
            float LargestMove = Seconds / ShapeMoveSeconds;
            for (int S = 0; S < ArrayWeight.Length; S++)
            {
                ArrayWeight[S] += Math.Clamp(ArrayWantedWeight[S] - ArrayWeight[S], -LargestMove, LargestMove);
            }

            Body.SetMorphWeights(FaceMesh, ArrayWeight);
        }

        // Shapes the face the way a scene asks, over the pose the body just took. World: where the scene puts the body.
        public void PoseScene(SceneFacePose ScenePose, Matrix World, bool EyesClosed)
        {
            float ClosedLidPart = Math.Max(ScenePose.BlinkPart, ScenePose.ClosedEyePart);
            if (EyesClosed)
            {
                ClosedLidPart = 1f;
            }

            Vector2 LookAngles = new Vector2(ScenePose.LookYaw, ScenePose.LookPitch);
            if (Direction != null && ScenePose.LookPart > 0f)
            {
                // A look at something behind the head stops as far as the eyes go.
                Vector2 PointAngles = Direction.GetAngles(World.ToNumerics(), ScenePose.LookPoint.ToNumerics());
                LookAngles += LimitLook(PointAngles) * ScenePose.LookPart;
            }

            FindWantedWeights(ScenePose, ClosedLidPart, LimitLook(LookAngles));
            Array.Copy(ArrayWantedWeight, ArrayWeight, ArrayWeight.Length);
            Body.SetMorphWeights(FaceMesh, ArrayWeight);
        }

        private static Vector2 LimitLook(Vector2 LookAngles)
        {
            return new Vector2(Math.Clamp(LookAngles.X, -LargestLookAngle, LargestLookAngle), Math.Clamp(LookAngles.Y, -LargestLookAngle, LargestLookAngle));
        }

        private float GetClosedLidPart(float Seconds, bool EyesClosed)
        {
            SecondsUntilBlink -= Seconds;
            if (SecondsUntilBlink <= -ShapeMoveSeconds - ClosedLidSeconds)
            {
                SecondsUntilBlink = GetLookSeconds();
            }

            if (EyesClosed || SecondsUntilBlink <= 0f)
            {
                return 1f;
            }

            return 0f;
        }

        private float GetLookSeconds()
        {
            return ShortestLookSeconds + Convert.ToSingle(BlinkDelay.NextDouble()) * (LongestLookSeconds - ShortestLookSeconds);
        }

        private void FindWantedWeights(SceneFacePose Pose, float ClosedLidPart, Vector2 LookAngles)
        {
            Array.Clear(ArrayWantedWeight, 0, ArrayWantedWeight.Length);
            float SilentPart = AddSounds(Pose);
            float LowLookPart = 0f;
            float ExpressionLidPart = 0f;
            foreach (SceneExpressionPart ShownPart in Pose.ListExpressionPart)
            {
                CharacterExpression Expression = CharacterExpression.Get(ShownPart.Expression);
                foreach (KeyValuePair<string, float> ShownShape in Expression.DicPartByShapeName)
                {
                    AddShape(ShownShape.Key, ShownShape.Value * ShownPart.Part);
                }

                foreach (KeyValuePair<string, float> ShownLidShape in Expression.DicPartByLidShapeName)
                {
                    AddShape(ShownLidShape.Key, ShownLidShape.Value * ShownPart.Part * (1f - ClosedLidPart));
                }

                float RestMouthPart = ShownPart.Part * SilentPart;
                float OpenSidePart = RestMouthPart * (1f - Pose.ClosedMouthPart);
                AddShape(RoundMouthName, Expression.RoundMouthPart * RestMouthPart);
                AddShape(OpenMouthName, Expression.OpenMouthPart * OpenSidePart);
                AddShape(WideMouthName, Expression.WideMouthPart * OpenSidePart);
                LowLookPart += Expression.LowLookPart * ShownPart.Part;
                ExpressionLidPart += Expression.ClosedLidPart * ShownPart.Part;
            }

            float ShownLidPart = Math.Max(ClosedLidPart, ExpressionLidPart);
            AddShape(LeftLidName, ShownLidPart);
            AddShape(RightLidName, ShownLidPart);
            // Eyes that look at something leave where the expression puts them.
            AddLook(LookAngles.X / LargestLookAngle, Math.Max(-1f, LookAngles.Y / LargestLookAngle - LowLookPart * (1f - Pose.LookPart)));
        }

        // Gives the mouth its sounds, and what they leave of it to the expression.
        private float AddSounds(SceneFacePose Pose)
        {
            float SilentPart = 0f;
            foreach (SceneSoundPart ShownPart in Pose.ListSoundPart)
            {
                if (ShownPart.Sound == SceneFacePose.MouthSounds.Silence)
                {
                    SilentPart += ShownPart.Part;
                    continue;
                }

                CharacterMouthShape MouthShape = CharacterMouthShape.Get(ShownPart.Sound);
                AddShape(OpenMouthName, MouthShape.OpenPart * ShownPart.Part);
                AddShape(RoundMouthName, MouthShape.RoundPart * ShownPart.Part);
                AddShape(WideMouthName, MouthShape.WidePart * ShownPart.Part);
            }

            return SilentPart;
        }

        // LeftPart: below 0 to the right. HighPart: below 0 for down.
        private void AddLook(float LeftPart, float HighPart)
        {
            AddShape(LeftLookName, Math.Max(0f, LeftPart));
            AddShape(RightLookName, Math.Max(0f, -LeftPart));
            AddShape(HighLookName, Math.Max(0f, HighPart));
            AddShape(LowLookName, Math.Max(0f, -HighPart));
        }

        private void AddShape(string ShapeName, float Part)
        {
            ArrayWantedWeight[DicIndexByShapeName[ShapeName]] += Part;
        }
    }
}
