using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;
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
        private readonly List<ModelAnimationLayer> ListShownLayer;
        private bool IsShown;

        public StageFace(ModelRoot ModelFile, StagePosedModel PosedModel)
        {
            this.PosedModel = PosedModel;
            SetRecordedClip = new HashSet<string>();
            foreach (Animation FileAnimation in ModelFile.LogicalAnimations)
            {
                if (FileAnimation.Name != ShapesName && MovesFace(FileAnimation))
                {
                    SetRecordedClip.Add(FileAnimation.Name);
                }
            }

            ListEyeNodeIndex = GetNodes(ListEyeJointName);
            Brows = new StageFacePart(PosedModel, ShapesName, ShapesPerSecond, GetNodes(ListBrowJointName));
            Lids = new StageFacePart(PosedModel, ShapesName, ShapesPerSecond, GetNodes(ListLidJointName));
            Mouth = new StageFacePart(PosedModel, ShapesName, ShapesPerSecond, GetNodes(ListMouthJointName));
            ListShownLayer = new List<ModelAnimationLayer>();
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
        private List<int> GetNodes(List<string> ListJointName)
        {
            List<int> ListNodeIndex = new List<int>();
            foreach (string JointName in ListJointName)
            {
                AddNode(ListNodeIndex, JointName);
                AddNode(ListNodeIndex, JointName + SizeNodeSuffix);
            }

            return ListNodeIndex;
        }

        private void AddNode(List<int> ListNodeIndex, string NodeName)
        {
            List<int> ListAttachedNode = PosedModel.GetAttachedNodes(new List<string>() { NodeName });
            if (ListAttachedNode.Count > 0)
            {
                ListNodeIndex.Add(ListAttachedNode[0]);
            }
        }

        /// <summary>
        /// Shows the face a scene gives to the character, over the pose of its body.
        /// </summary>
        public void Pose(SceneFacePose Face)
        {
            ListShownLayer.Clear();
            IsShown = !SetRecordedClip.Contains(PosedModel.ActiveAnimationName);
            if (IsShown)
            {
                Brows.StartShapes();
                Lids.StartShapes();
                Mouth.StartShapes();
                float ClosedLidPart = Math.Max(Face.ClosedEyePart, Face.BlinkPart);
                float SilentPart = GetSilentPart(Face);
                foreach (SceneExpressionPart ShownPart in Face.ListExpressionPart)
                {
                    int ExpressionShape = ListExpression.IndexOf(ShownPart.Expression) * 2;
                    Brows.AddShape(ListShownLayer, ExpressionShape + Face.ClosedBrowPart, ShownPart.Part);
                    Lids.AddShape(ListShownLayer, ExpressionShape + ClosedLidPart, ShownPart.Part);
                    Mouth.AddShape(ListShownLayer, ExpressionShape + Face.ClosedMouthPart, ShownPart.Part * SilentPart);
                }

                foreach (SceneSoundPart ShownPart in Face.ListSoundPart)
                {
                    if (ShownPart.Sound != SceneFacePose.MouthSounds.Silence)
                    {
                        Mouth.AddShape(ListShownLayer, FirstSoundShape + ListSound.IndexOf(ShownPart.Sound), GetSoundPart(ShownPart));
                    }
                }
            }

            PosedModel.ShowFaceLayers(ListShownLayer);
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
        /// The pose of a node with the eyes turned the way the face looks. BonePose: where the node is in the model; World: where the model stands.
        /// </summary>
        public Matrix GetTurnedPose(SceneFacePose Face, int NodeIndex, Matrix BonePose, Matrix World)
        {
            if (!IsShown || !ListEyeNodeIndex.Contains(NodeIndex))
            {
                return BonePose;
            }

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
