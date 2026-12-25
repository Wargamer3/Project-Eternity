using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The face of a character whose model has an animation made of shapes, one on each of its frames: the expressions, then the mouth of each sound. The brows, the eyes and the
    /// mouth each show their own shape. A clip that moves the face itself, recorded with the body, shows as it is.
    /// </summary>
    public sealed class StageFace
    {
        private const string ShapesName = "Face";
        private const float ShapesPerSecond = 30;
        // The joint every recorded face moves.
        private const string RecordedJointName = "C_jaw";
        // The size of a joint is on a node of its own, which bears its name.
        private const string SizeNodeSuffix = "_size";
        private const int FirstSoundShape = 51;
        private const int ShapeCount = 69;
        // The mouth only opens halfway to the shape of an A.
        private const float OpenSoundPart = 0.5f;
        // How far the eyes turn, in degrees.
        private const float LargestEyeYaw = 35;
        private const float LargestEyePitch = 25;

        private static readonly List<string> ListBrowJointName = new List<string>
        {
            "R_brow", "R_broIn", "R_wrin", "L_brow", "L_broIn", "L_wrin", "C_wrin"
        };
        private static readonly List<string> ListLidJointName = new List<string>
        {
            "R_Ulid", "R_UlidW", "R_shade", "L_Ulid", "L_UlidW", "L_shade", "C_Ulid", "R_Dlid", "L_Dlid", "C_Dlid", "R_tear", "L_tear", "R_cheek", "L_cheek"
        };
        private static readonly List<string> ListMouthJointName = new List<string>
        {
            "C_jaw", "C_tong", "C_chin", "C_D", "R_D", "L_D", "C_U", "R_U", "L_U", "R_cor", "R_corW", "L_cor", "L_corW", "R_puff", "L_puff", "R_nose", "L_nose", "C_throat", "muzz"
        };
        private static readonly List<string> ListEyeJointName = new List<string>
        {
            "R_eye", "L_eye"
        };
        // Each expression has two shapes: eyes and mouth open, then closed.
        private static readonly List<SceneDialoguePage.Expressions> ListExpression = new List<SceneDialoguePage.Expressions>
        {
            SceneDialoguePage.Expressions.Neutral, SceneDialoguePage.Expressions.Serious, SceneDialoguePage.Expressions.Gentle, SceneDialoguePage.Expressions.Happy,
            SceneDialoguePage.Expressions.Smiling, SceneDialoguePage.Expressions.Laughing, SceneDialoguePage.Expressions.Delighted, SceneDialoguePage.Expressions.Angry,
            SceneDialoguePage.Expressions.Annoyed, SceneDialoguePage.Expressions.Furious, SceneDialoguePage.Expressions.Tense, SceneDialoguePage.Expressions.Worried,
            SceneDialoguePage.Expressions.Sad, SceneDialoguePage.Expressions.Surprised, SceneDialoguePage.Expressions.Scared, SceneDialoguePage.Expressions.Weary,
            SceneDialoguePage.Expressions.Disappointed, SceneDialoguePage.Expressions.Crying, SceneDialoguePage.Expressions.Hurt, SceneDialoguePage.Expressions.Asleep
        };
        private static readonly List<SceneFacePose.MouthSounds> ListSound = new List<SceneFacePose.MouthSounds>
        {
            SceneFacePose.MouthSounds.A, SceneFacePose.MouthSounds.I, SceneFacePose.MouthSounds.U, SceneFacePose.MouthSounds.E, SceneFacePose.MouthSounds.O,
            SceneFacePose.MouthSounds.K, SceneFacePose.MouthSounds.S, SceneFacePose.MouthSounds.H, SceneFacePose.MouthSounds.M, SceneFacePose.MouthSounds.Y,
            SceneFacePose.MouthSounds.R, SceneFacePose.MouthSounds.D, SceneFacePose.MouthSounds.ShortU, SceneFacePose.MouthSounds.N, SceneFacePose.MouthSounds.Hum,
            SceneFacePose.MouthSounds.J, SceneFacePose.MouthSounds.L, SceneFacePose.MouthSounds.F
        };

        private readonly StagePosedModel PosedModel;
        // The clips that move the face themselves.
        private readonly HashSet<string> SetRecordedClip;
        private readonly List<int> ListEyeNodeIndex;
        private readonly StageFacePart Brows;
        private readonly StageFacePart Lids;
        private readonly StageFacePart Mouth;
        // From the head to the ends of the face: what holds a joint comes before it.
        private readonly List<StageFaceJoint> ListJoint;
        private readonly Dictionary<int, Matrix> DicPoseByNodeIndex;
        private bool IsShown;

        public StageFace(ModelRoot ModelFile, StagePosedModel PosedModel)
        {
            this.PosedModel = PosedModel;
            SetRecordedClip = new HashSet<string>();
            Animation FileShapes = null;
            foreach (Animation FileAnimation in ModelFile.LogicalAnimations)
            {
                if (FileAnimation.Name == ShapesName)
                {
                    FileShapes = FileAnimation;
                }
                else if (MovesFace(FileAnimation))
                {
                    SetRecordedClip.Add(FileAnimation.Name);
                }
            }

            ListJoint = new List<StageFaceJoint>();
            DicPoseByNodeIndex = new Dictionary<int, Matrix>();
            Brows = new StageFacePart(GetJoints(ModelFile, FileShapes, ListBrowJointName));
            Lids = new StageFacePart(GetJoints(ModelFile, FileShapes, ListLidJointName));
            Mouth = new StageFacePart(GetJoints(ModelFile, FileShapes, ListMouthJointName));
            ListEyeNodeIndex = new List<int>();
            foreach (string JointName in ListEyeJointName)
            {
                ListEyeNodeIndex.AddRange(PosedModel.GetAttachedNodes(new List<string>() { JointName }));
            }
        }

        /// <summary>
        /// Tells whether a model has the shapes of a face.
        /// </summary>
        public static bool IsIn(ModelRoot ModelFile)
        {
            foreach (Animation FileAnimation in ModelFile.LogicalAnimations)
            {
                if (FileAnimation.Name == ShapesName)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool MovesFace(Animation FileAnimation)
        {
            foreach (AnimationChannel Channel in FileAnimation.Channels)
            {
                if (Channel.TargetNode.Name == RecordedJointName)
                {
                    return true;
                }
            }

            return false;
        }

        // The joints the model has, with the nodes of their sizes. Not every face has them all.
        private List<StageFaceJoint> GetJoints(ModelRoot ModelFile, Animation FileShapes, List<string> ListJointName)
        {
            List<StageFaceJoint> ListPartJoint = new List<StageFaceJoint>();
            foreach (Node FileNode in ModelFile.LogicalNodes)
            {
                if (IsNamed(FileNode, ListJointName))
                {
                    int NodeIndex = PosedModel.GetAttachedNodes(new List<string>() { FileNode.Name })[0];
                    StageFaceJoint PartJoint = new StageFaceJoint(FileNode, FileShapes, ShapeCount, ShapesPerSecond, NodeIndex, PosedModel.GetHoldingNode(NodeIndex));
                    ListPartJoint.Add(PartJoint);
                    AddJoint(PartJoint);
                }
            }

            return ListPartJoint;
        }

        private static bool IsNamed(Node FileNode, List<string> ListJointName)
        {
            foreach (string JointName in ListJointName)
            {
                if (FileNode.Name == JointName || FileNode.Name == JointName + SizeNodeSuffix)
                {
                    return true;
                }
            }

            return false;
        }

        // A node always comes after the one that holds it.
        private void AddJoint(StageFaceJoint AddedJoint)
        {
            int JointIndex = ListJoint.Count;
            while (JointIndex > 0 && ListJoint[JointIndex - 1].NodeIndex > AddedJoint.NodeIndex)
            {
                JointIndex--;
            }

            ListJoint.Insert(JointIndex, AddedJoint);
        }

        /// <summary>
        /// Shows the face a scene gives to the character, over the pose of its body.
        /// </summary>
        public void Pose(SceneFacePose Face)
        {
            IsShown = !SetRecordedClip.Contains(PosedModel.ActiveAnimationName);
            if (!IsShown)
            {
                return;
            }

            MixShapes(Face);
            foreach (StageFaceJoint ShownJoint in ListJoint)
            {
                if (!DicPoseByNodeIndex.TryGetValue(ShownJoint.HoldingNodeIndex, out Matrix HoldingPose))
                {
                    HoldingPose = PosedModel.GetNodeModelTransform(ShownJoint.HoldingNodeIndex);
                }

                DicPoseByNodeIndex[ShownJoint.NodeIndex] = ShownJoint.GetPose(HoldingPose);
            }
        }

        private void MixShapes(SceneFacePose Face)
        {
            Brows.StartShapes();
            Lids.StartShapes();
            Mouth.StartShapes();
            float ClosedLidPart = Math.Max(Face.ClosedEyePart, Face.BlinkPart);
            float SilentPart = GetSilentPart(Face);
            foreach (SceneExpressionPart ShownPart in Face.ListExpressionPart)
            {
                int ExpressionShape = ListExpression.IndexOf(ShownPart.Expression) * 2;
                Brows.AddShape(ExpressionShape + Face.ClosedBrowPart, ShownPart.Part);
                Lids.AddShape(ExpressionShape + ClosedLidPart, ShownPart.Part);
                Mouth.AddShape(ExpressionShape + Face.ClosedMouthPart, ShownPart.Part * SilentPart);
            }

            foreach (SceneSoundPart ShownPart in Face.ListSoundPart)
            {
                if (ShownPart.Sound != SceneFacePose.MouthSounds.Silence)
                {
                    Mouth.AddShape(FirstSoundShape + ListSound.IndexOf(ShownPart.Sound), GetSoundPart(ShownPart));
                }
            }
        }

        private static float GetSoundPart(SceneSoundPart ShownPart)
        {
            if (ShownPart.Sound == SceneFacePose.MouthSounds.A)
            {
                return ShownPart.Part * OpenSoundPart;
            }

            return ShownPart.Part;
        }

        // What the sounds leave to the mouth of the expression.
        private static float GetSilentPart(SceneFacePose Face)
        {
            float SilentPart = 1;
            foreach (SceneSoundPart ShownPart in Face.ListSoundPart)
            {
                if (ShownPart.Sound != SceneFacePose.MouthSounds.Silence)
                {
                    SilentPart -= GetSoundPart(ShownPart);
                }
            }

            return SilentPart;
        }

        /// <summary>
        /// Where a node is in the model once the face shows. BonePose: where the body puts it; World: where the model stands.
        /// </summary>
        public Matrix GetShownPose(SceneFacePose Face, int NodeIndex, Matrix BonePose, Matrix World)
        {
            if (!IsShown)
            {
                return BonePose;
            }

            if (DicPoseByNodeIndex.TryGetValue(NodeIndex, out Matrix FacePose))
            {
                return FacePose;
            }

            if (ListEyeNodeIndex.Contains(NodeIndex))
            {
                return GetTurnedPose(Face, BonePose, World);
            }

            return BonePose;
        }

        private static Matrix GetTurnedPose(SceneFacePose Face, Matrix BonePose, Matrix World)
        {
            // An eye looks along its X axis, its Y axis points down and its Z axis to the left of the face.
            float Yaw = Face.LookYaw;
            float Pitch = Face.LookPitch;
            if (Face.LookPart > 0)
            {
                Vector3 LookWay = Vector3.Transform(Face.LookPoint, Matrix.Invert(BonePose * World));
                float WayYaw = MathHelper.ToDegrees(MathF.Atan2(LookWay.Z, LookWay.X));
                float WayPitch = MathHelper.ToDegrees(MathF.Atan2(-LookWay.Y, new Vector2(LookWay.X, LookWay.Z).Length()));
                Yaw += Math.Clamp(WayYaw, -LargestEyeYaw, LargestEyeYaw) * Face.LookPart;
                Pitch += Math.Clamp(WayPitch, -LargestEyePitch, LargestEyePitch) * Face.LookPart;
            }

            Yaw = MathHelper.ToRadians(Math.Clamp(Yaw, -LargestEyeYaw, LargestEyeYaw));
            Pitch = MathHelper.ToRadians(Math.Clamp(Pitch, -LargestEyePitch, LargestEyePitch));
            return Matrix.CreateRotationZ(-Pitch) * Matrix.CreateRotationY(-Yaw) * BonePose;
        }
    }
}
