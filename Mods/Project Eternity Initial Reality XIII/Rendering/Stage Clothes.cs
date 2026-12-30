using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;
using ProjectEternity.Core.Rendering;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// What no animation says of a character, calculated while a scene plays: its knees and elbows, that follow rules, then its clothes and its hair, that hang. The clothes move thirty
    /// times a second; the pictures between two steps show them on their way from one to the other.
    /// </summary>
    public sealed class StageClothes
    {
        private const float StepsPerSecond = 30;
        // The steps calculated on the first pose of a clip, so that everything already hangs when it starts.
        private const int StepsBeforeStart = 6;
        // Past that, the clothes start over instead of catching up with a pose that nothing calculated.
        private const int MostStepsOnPose = 15;
        // When a scene jumps far into a clip, the clothes start this many steps before: they have forgotten what was before by then.
        private const int MostStepsToCatchUp = 90;
        private const float SameStep = 0.001f;
        // How far a joint can be from where it was when a clip follows another one, in metres. Past that, the character is somewhere else.
        private const float NearestPose = 0.15f;

        // What poses the character by its animations, with its head turned.
        private readonly StageNeck Neck;
        private readonly StageJointTree Tree;
        private readonly StageWatchedJoint[] ArrayWatched;
        private readonly StageJointRule[] ArrayRule;
        private readonly StageCloth[] ArrayCloth;
        private readonly Dictionary<string, StageClip> DicClipByName;
        // The clips that are made to follow another one, like the gestures of a conversation: the clothes go on instead of starting over.
        private readonly HashSet<string> SetFollowingClipName;
        private readonly StageJointPose RestPose;
        // The pose of the step being calculated.
        private readonly StageJointPose StepPose;
        // The pose that may follow it.
        private readonly StageJointPose NextPose;
        // The joints that the rules or the clothes move, as they are after the last step, after the one before it, then on the picture.
        private readonly int[] ArrayCalculatedJointIndex;
        private readonly StageJointKey[] ArrayLastKey;
        private readonly StageJointKey[] ArrayFormerKey;
        private readonly StageJointKey[] ArrayShownKey;
        // Which of them only the clothes turn.
        private readonly bool[] ArrayIsCloth;
        private readonly List<StageCloth> ListMovingCloth;
        // The joints that are not where the skeleton has them, from the ones that hold to the ones that hang.
        private readonly int[] ArrayMovedJointIndex;
        private readonly bool[] ArrayIsMoved;
        // Those that only follow what holds them.
        private readonly bool[] ArrayIsFollowing;
        // The joints to read in the skeleton before the rules.
        private readonly int[] ArrayReadJointIndex;
        private readonly Matrix4x4[] ArrayShownTransform;

        private string ClipName;
        private StageClip Clip;
        // How many steps of the clip are calculated.
        private int LastStep;
        private double LastSeconds;
        // The steps look at the clip; otherwise at the pose the skeleton has now.
        private bool IsOnClip;

        /// <param name="ModelFile">The model of the scene, with its clips.</param>
        /// <param name="WornFile">The model of what the character wears: the same one, or an outfit with the same joints.</param>
        public StageClothes(ModelRoot ModelFile, ModelRoot WornFile, IPosedModel Skeleton, StageNeck Neck)
        {
            this.Neck = Neck;
            JsonNode Settings = WornFile.DefaultScene.Extras["Clothes"];
            Tree = new StageJointTree(ModelFile, Skeleton);
            RestPose = new StageJointPose(Tree);
            StepPose = new StageJointPose(Tree);
            NextPose = new StageJointPose(Tree);
            ListMovingCloth = new List<StageCloth>();
            ArrayWatched = new StageWatchedJoint[0];
            ArrayRule = new StageJointRule[0];
            if (Settings["Rules"] != null)
            {
                ArrayWatched = ReadWatchedJoints(Settings["Rules"], Tree);
                ArrayRule = ReadRules(Settings["Rules"], Tree, ArrayWatched);
            }

            List<int> ListCalculatedJoint = new List<int>();
            foreach (StageJointRule Rule in ArrayRule)
            {
                if (!ListCalculatedJoint.Contains(Rule.JointIndex))
                {
                    ListCalculatedJoint.Add(Rule.JointIndex);
                }
            }

            List<int> ListClothJoint = new List<int>();
            ArrayCloth = new StageCloth[0];
            if (Settings["Groups"] != null)
            {
                JsonArray ListClothSettings = Settings["Groups"].AsArray();
                ArrayCloth = new StageCloth[ListClothSettings.Count];
                for (int C = 0; C < ArrayCloth.Length; C++)
                {
                    ArrayCloth[C] = new StageCloth(ListClothSettings[C], Tree);
                    foreach (int TurnedJointIndex in ArrayCloth[C].ListTurnedJointIndex)
                    {
                        if (!ListClothJoint.Contains(TurnedJointIndex))
                        {
                            ListClothJoint.Add(TurnedJointIndex);
                        }
                    }
                }
            }

            foreach (int ClothJointIndex in ListClothJoint)
            {
                if (!ListCalculatedJoint.Contains(ClothJointIndex))
                {
                    ListCalculatedJoint.Add(ClothJointIndex);
                }
            }

            ArrayCalculatedJointIndex = ListCalculatedJoint.ToArray();
            ArrayLastKey = new StageJointKey[ArrayCalculatedJointIndex.Length];
            ArrayFormerKey = new StageJointKey[ArrayCalculatedJointIndex.Length];
            ArrayShownKey = new StageJointKey[Tree.GroundIndex];
            ArrayIsCloth = new bool[ArrayCalculatedJointIndex.Length];
            for (int J = 0; J < ArrayIsCloth.Length; J++)
            {
                ArrayIsCloth[J] = ListClothJoint.Contains(ArrayCalculatedJointIndex[J]);
            }

            DicClipByName = new Dictionary<string, StageClip>();
            foreach (Animation FileAnimation in ModelFile.LogicalAnimations)
            {
                DicClipByName[FileAnimation.Name] = new StageClip(FileAnimation, Tree);
            }

            SetFollowingClipName = new HashSet<string>();
            JsonNode ListFollowingClipName = null;
            if (IsIn(ModelFile))
            {
                ListFollowingClipName = ModelFile.DefaultScene.Extras["Clothes"]["Following"];
            }

            if (ListFollowingClipName != null)
            {
                foreach (JsonNode FollowingClipName in ListFollowingClipName.AsArray())
                {
                    SetFollowingClipName.Add(FollowingClipName.GetValue<string>());
                }
            }

            ArrayIsMoved = new bool[Tree.GroundIndex];
            ArrayIsFollowing = new bool[Tree.GroundIndex];
            ArrayMovedJointIndex = GetMovedJoints();
            ArrayReadJointIndex = GetReadJoints();
            ArrayShownTransform = new Matrix4x4[Tree.GroundIndex];
            ClipName = string.Empty;
        }

        /// <summary>
        /// Tells whether a model has clothes or joints that the scene has to calculate.
        /// </summary>
        public static bool IsIn(ModelRoot ModelFile)
        {
            JsonNode Settings = ModelFile.DefaultScene.Extras;
            return Settings != null && Settings["Clothes"] != null;
        }

        private static StageWatchedJoint[] ReadWatchedJoints(JsonNode Settings, StageJointTree Tree)
        {
            JsonArray ListWatchedSettings = Settings["Watched"].AsArray();
            StageWatchedJoint[] ArrayReadJoint = new StageWatchedJoint[ListWatchedSettings.Count];
            for (int W = 0; W < ArrayReadJoint.Length; W++)
            {
                ArrayReadJoint[W] = new StageWatchedJoint(ListWatchedSettings[W], Tree);
            }

            return ArrayReadJoint;
        }

        private static StageJointRule[] ReadRules(JsonNode Settings, StageJointTree Tree, StageWatchedJoint[] ArrayWatched)
        {
            JsonArray ListRuleSettings = Settings["Rules"].AsArray();
            StageJointRule[] ArrayReadRule = new StageJointRule[ListRuleSettings.Count];
            for (int R = 0; R < ArrayReadRule.Length; R++)
            {
                ArrayReadRule[R] = new StageJointRule(ListRuleSettings[R], Tree, ArrayWatched);
                foreach (StageWatchedJoint WatchedJoint in ArrayWatched)
                {
                    WatchedJoint.FollowRule(ArrayReadRule[R].JointIndex, Tree);
                }
            }

            return ArrayReadRule;
        }

        private int[] GetMovedJoints()
        {
            foreach (int CalculatedJointIndex in ArrayCalculatedJointIndex)
            {
                ArrayIsMoved[CalculatedJointIndex] = true;
                foreach (int AttachedIndex in Tree.ArrayAttachedIndex[CalculatedJointIndex])
                {
                    ArrayIsMoved[AttachedIndex] = true;
                    ArrayIsFollowing[AttachedIndex] = true;
                }
            }

            foreach (int CalculatedJointIndex in ArrayCalculatedJointIndex)
            {
                ArrayIsFollowing[CalculatedJointIndex] = false;
            }

            List<int> ListMovedJoint = new List<int>();
            for (int J = 0; J < Tree.GroundIndex; J++)
            {
                if (ArrayIsMoved[J])
                {
                    ListMovedJoint.Add(J);
                }
            }

            return ListMovedJoint.ToArray();
        }

        // The rules can look at any joint: all of them are read, but those that nothing holds and that hold nothing.
        private int[] GetReadJoints()
        {
            List<int> ListReadJoint = new List<int>();
            for (int J = 0; J < Tree.GroundIndex; J++)
            {
                if (Tree.ArrayHolderIndex[J] >= 0 || Tree.ArrayAttachedIndex[J].Length > 0)
                {
                    ListReadJoint.Add(J);
                }
            }

            return ListReadJoint.ToArray();
        }

        public bool Moves(int NodeIndex)
        {
            return NodeIndex >= 0 && NodeIndex < ArrayIsMoved.Length && ArrayIsMoved[NodeIndex];
        }

        /// <summary>
        /// Where a joint that moves is in the model, as it was shown last.
        /// </summary>
        public Matrix4x4 GetShownTransform(int NodeIndex)
        {
            return ArrayShownTransform[NodeIndex];
        }

        /// <summary>
        /// Forgets the scene before: the next clip starts over.
        /// </summary>
        public void Rest()
        {
            Clip = null;
            ClipName = string.Empty;
        }

        /// <summary>
        /// Follows a clip that plays alone. The clothes look at the pose the clip will have on the next step, so that they are never late.
        /// </summary>
        public void ShowClip(string PlayedClipName, double Seconds)
        {
            float Step = Convert.ToSingle(Seconds * StepsPerSecond);
            int StepBefore = Convert.ToInt32(MathF.Floor(Step + SameStep));
            int NextStep = StepBefore;
            if (Step - StepBefore > SameStep)
            {
                NextStep++;
            }

            IsOnClip = true;
            if (Clip == null || ClipName != PlayedClipName || StepBefore < LastStep - 1 || NextStep > LastStep + MostStepsToCatchUp)
            {
                bool FollowsLastStep = Follows(PlayedClipName, StepBefore);
                ClipName = PlayedClipName;
                Clip = DicClipByName[PlayedClipName];
                if (FollowsLastStep)
                {
                    LastStep = StepBefore;
                }
                else
                {
                    StartClothes(Math.Max(0, NextStep - MostStepsToCatchUp));
                }
            }

            while (LastStep < NextStep)
            {
                LastStep++;
                PoseForStep(LastStep);
                MoveClothes();
            }

            LastSeconds = Seconds;
            // The step before the last one can already be behind.
            float Progress = Math.Clamp(1 - (LastStep - Step), 0, 1);
            for (int J = 0; J < ArrayCalculatedJointIndex.Length; J++)
            {
                ArrayShownKey[ArrayCalculatedJointIndex[J]] = new StageJointKey(ArrayFormerKey[J], ArrayLastKey[J], Progress);
            }

            PlaceMovedJoints();
        }

        /// <summary>
        /// Follows a pose that several clips make together. Nothing says what it will be next: the clothes are a step late.
        /// </summary>
        public void ShowPose(string PlayedClipName, double Seconds)
        {
            float Step = Convert.ToSingle(Seconds * StepsPerSecond);
            int PoseStep = Convert.ToInt32(MathF.Floor(Step + SameStep));
            IsOnClip = false;
            bool StartsOver = ClipName.Length == 0 || (ClipName == PlayedClipName && (Seconds < LastSeconds || PoseStep > LastStep + MostStepsOnPose));
            if (ClipName != PlayedClipName)
            {
                // The clothes go on from one clip to the next.
                DicClipByName.TryGetValue(PlayedClipName, out Clip);
                ClipName = PlayedClipName;
                LastStep = PoseStep - 1;
            }

            if (StartsOver)
            {
                if (ClipName.Length > 0 && SetFollowingClipName.Contains(PlayedClipName) && SkeletonIsNearLastStep())
                {
                    LastStep = PoseStep - 1;
                }
                else
                {
                    StartClothes(PoseStep);
                }
            }

            while (LastStep < PoseStep)
            {
                LastStep++;
                PoseForStep(LastStep);
                MoveClothes();
            }

            LastSeconds = Seconds;
            // The body is never late: what follows its rules is calculated for the picture.
            ReadSkeleton(StepPose);
            ApplyRules(StepPose);
            float Progress = Math.Clamp(Step - PoseStep, 0, 1);
            for (int J = 0; J < ArrayCalculatedJointIndex.Length; J++)
            {
                int JointIndex = ArrayCalculatedJointIndex[J];
                ArrayShownKey[JointIndex] = new StageJointKey(StepPose, JointIndex);
                if (ArrayIsCloth[J] && ListMovingCloth.Count > 0)
                {
                    ArrayShownKey[JointIndex].Turn = new StageJointKey(ArrayFormerKey[J], ArrayLastKey[J], Progress).Turn;
                }
            }

            PlaceMovedJoints();
        }

        // Whether a clip goes on from the last step: it is made for it, and its pose is nearly the same.
        private bool Follows(string NextClipName, int Step)
        {
            if (Clip == null || !SetFollowingClipName.Contains(NextClipName))
            {
                return false;
            }

            StageClip NextClip = DicClipByName[NextClipName];
            foreach (StageCloth WornCloth in ArrayCloth)
            {
                if (WornCloth.IsRecordedIn(Clip) != WornCloth.IsRecordedIn(NextClip))
                {
                    return false;
                }
            }

            NextClip.ApplyTo(NextPose, Step / StepsPerSecond);
            return IsNearLastStep();
        }

        private bool SkeletonIsNearLastStep()
        {
            ReadSkeleton(NextPose);
            return IsNearLastStep();
        }

        private bool IsNearLastStep()
        {
            foreach (int JointIndex in ArrayReadJointIndex)
            {
                if (!ArrayIsMoved[JointIndex] && Vector3.DistanceSquared(StepPose.GetModelPlace(JointIndex), NextPose.GetModelPlace(JointIndex)) > NearestPose * NearestPose)
                {
                    return false;
                }
            }

            return true;
        }

        // Everything goes where the character has it, then hangs for a moment.
        private void StartClothes(int FirstStep)
        {
            LastStep = FirstStep;
            PoseForStep(FirstStep);
            ListMovingCloth.Clear();
            foreach (StageCloth WornCloth in ArrayCloth)
            {
                if (Clip == null || !WornCloth.IsRecordedIn(Clip))
                {
                    ListMovingCloth.Add(WornCloth);
                    WornCloth.Start(StepPose, RestPose, Tree);
                }
            }

            for (int S = 0; S <= StepsBeforeStart; S++)
            {
                PoseForStep(FirstStep);
                MoveClothes();
            }

            Array.Copy(ArrayLastKey, ArrayFormerKey, ArrayLastKey.Length);
        }

        private void PoseForStep(int Step)
        {
            if (IsOnClip)
            {
                Clip.ApplyTo(StepPose, Step / StepsPerSecond);
            }
            else
            {
                ReadSkeleton(StepPose);
            }

            ApplyRules(StepPose);
            PlaceGround(Clip != null && Clip.TurnsWhole);
        }

        // The ground is under the feet, unless the character turns as a whole: it is then as far under its hips as when it stands.
        private void PlaceGround(bool TurnsWhole)
        {
            if (TurnsWhole)
            {
                StepPose.SetPlace(Tree.GroundIndex, new Vector3(0, -RestPose.GetModelPlace(Tree.HipIndex).Y, 0));
                StepPose.SetTurn(Tree.GroundIndex, Quaternion.Identity);
            }
            else if (Tree.FeetIndex >= 0)
            {
                StepPose.SetPlace(Tree.GroundIndex, StepPose.GetModelPlace(Tree.FeetIndex));
                StepPose.SetTurn(Tree.GroundIndex, StepPose.GetModelTurn(Tree.FeetIndex));
            }
        }

        private void ApplyRules(StageJointPose Pose)
        {
            foreach (StageWatchedJoint WatchedJoint in ArrayWatched)
            {
                WatchedJoint.Forget();
            }

            foreach (StageJointRule Rule in ArrayRule)
            {
                Rule.ApplyTo(Pose);
            }
        }

        private void MoveClothes()
        {
            foreach (StageCloth MovingCloth in ListMovingCloth)
            {
                MovingCloth.Move(StepPose);
            }

            for (int J = 0; J < ArrayCalculatedJointIndex.Length; J++)
            {
                ArrayFormerKey[J] = ArrayLastKey[J];
                ArrayLastKey[J] = new StageJointKey(StepPose, ArrayCalculatedJointIndex[J]);
            }
        }

        private void ReadSkeleton(StageJointPose Pose)
        {
            foreach (int JointIndex in ArrayReadJointIndex)
            {
                Microsoft.Xna.Framework.Matrix Transform = Neck.GetNodeModelTransform(JointIndex);
                Matrix4x4 Turn = new Matrix4x4(
                    Transform.M11, Transform.M12, Transform.M13, 0,
                    Transform.M21, Transform.M22, Transform.M23, 0,
                    Transform.M31, Transform.M32, Transform.M33, 0,
                    0, 0, 0, 1);
                Pose.TakeModelPose(JointIndex, new Vector3(Transform.M41, Transform.M42, Transform.M43), Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(Turn)));
            }
        }

        // Puts in the model what moved, and what hangs from it.
        private void PlaceMovedJoints()
        {
            foreach (int JointIndex in ArrayMovedJointIndex)
            {
                int HolderIndex = Tree.ArrayHolderIndex[JointIndex];
                Matrix4x4 HolderTransform = GetNumerics(Neck.GetNodeModelTransform(HolderIndex));
                Matrix4x4 Transform = ArrayShownKey[JointIndex].GetTransform();
                if (ArrayIsFollowing[JointIndex] && Matrix4x4.Invert(HolderTransform, out Matrix4x4 FromHolder))
                {
                    Transform = GetNumerics(Neck.GetNodeModelTransform(JointIndex)) * FromHolder;
                }

                if (HolderIndex >= 0 && ArrayIsMoved[HolderIndex])
                {
                    HolderTransform = ArrayShownTransform[HolderIndex];
                }

                ArrayShownTransform[JointIndex] = Transform * HolderTransform;
            }
        }

        private static Matrix4x4 GetNumerics(Microsoft.Xna.Framework.Matrix Transform)
        {
            return new Matrix4x4(
                Transform.M11, Transform.M12, Transform.M13, Transform.M14,
                Transform.M21, Transform.M22, Transform.M23, Transform.M24,
                Transform.M31, Transform.M32, Transform.M33, Transform.M34,
                Transform.M41, Transform.M42, Transform.M43, Transform.M44);
        }
    }
}
