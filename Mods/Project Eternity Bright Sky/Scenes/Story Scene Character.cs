using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character of Dark Cloud 2 lent to a scene of the scene editor: the scene poses and places it, the game draws it with its light and its shadow. Its
    /// World Name is the pack a script loads, such as "event/e300/e304/e304_lin.chr", or Max or Monica, who come in the clothes they wear; packs of motions
    /// loaded over it follow after a " + ". After a " @ " comes the scene's name of the character that holds it, a "|" and the part it hangs from, its
    /// place then counted from there. Two characters of the same packs differ by what follows a " #". Its clips are the motions of them all, by their places.
    /// </summary>
    public class StorySceneCharacter : IPosedModel
    {
        public const string PackSeparator = " + ";
        public const string HolderSeparator = " @ ";
        public const string CopySeparator = " #";
        private const float EndMargin = 0.001f;
        public const char NodeSeparator = '|';
        private const string NumberFormat = "000";

        public readonly StoryEventCharacter Character;
        private readonly List<string> ListClipName;
        private readonly List<MonsterMotion> ListMotion;

        /// <summary>
        /// The clip that plays and where it stands.
        /// </summary>
        private int ActiveClip;
        private double ActiveSeconds;

        public StorySceneCharacter(StoryEventCharacter Character)
        {
            this.Character = Character;
            ListClipName = new List<string>();
            ListMotion = new List<MonsterMotion>();
            for (int M = 0; M < Character.Motion.MotionCount; ++M)
            {
                ListClipName.Add(GetClipName(Character.Motion.GetMotionName(M), M));
                ListMotion.Add(Character.Motion.GetMotion(M));
            }

            ActiveClip = -1;
            ActiveSeconds = 0d;
        }

        public static string GetClipName(string MotionName, int Motion)
        {
            return Motion.ToString(NumberFormat, CultureInfo.InvariantCulture) + " " + MotionName;
        }

        /// <summary>
        /// Takes the place the scene gives the character on the frame drawn.
        /// </summary>
        public void Place(Vector3 Position, Quaternion Rotation, Vector3 Scale, float Opacity)
        {
            Character.SetPosition(Position);
            Character.SetRotation(EditedSceneCharacter.GetTurns(Matrix.CreateFromQuaternion(Rotation)));
            Character.SetScale(Scale);
            Character.IsShown = Opacity > 0f && Scale != Vector3.Zero;
            Character.SetOpacity(Opacity);
        }

        private IPosedModel Model
        {
            get
            {
                return Character.Model.PosedModel;
            }
        }

        public IReadOnlyList<string> AnimationNames
        {
            get
            {
                return ListClipName;
            }
        }

        public int SelectedAnimationIndex
        {
            get
            {
                return ActiveClip;
            }
        }

        public string ActiveAnimationName
        {
            get
            {
                if (ActiveClip < 0)
                {
                    return string.Empty;
                }

                return ListClipName[ActiveClip];
            }
        }

        public double AnimationSeconds
        {
            get
            {
                return ActiveSeconds;
            }
        }

        public double AnimationDuration(string Name)
        {
            int Clip = ListClipName.IndexOf(Name);
            if (Clip < 0)
            {
                return 0d;
            }

            return ListMotion[Clip].GetSeconds(ListMotion[Clip].End);
        }

        public void PlayAnimation(string Name)
        {
            ActiveClip = ListClipName.IndexOf(Name);
        }

        public void StopAnimation()
        {
            ActiveClip = -1;
        }

        public void SetAnimationSeconds(double Seconds)
        {
            ActiveSeconds = Seconds;
            if (ActiveClip >= 0)
            {
                Character.Motion.SetPose(ActionMotion.NoMotion, 0f, ActiveClip, GetMotionFrame(ActiveClip, Seconds), 1f);
            }
        }

        /// <summary>
        /// The key frame of a motion, its very last one at its end: some smoke is only gone there.
        /// </summary>
        private float GetMotionFrame(int Clip, double Seconds)
        {
            float MotionFrame = ListMotion[Clip].GetFrame((float)Seconds);
            if (Math.Abs(ListMotion[Clip].End - MotionFrame) < EndMargin)
            {
                return ListMotion[Clip].End;
            }

            return MotionFrame;
        }

        /// <summary>
        /// A blend, from the pose of the clip before the last to that of the last.
        /// </summary>
        public void SetAnimationPoseSequence(List<Animated3DModel.AnimationPoseSample> ListPoseSample)
        {
            if (ListPoseSample.Count == 0)
            {
                return;
            }

            Animated3DModel.AnimationPoseSample LastSample = ListPoseSample[ListPoseSample.Count - 1];
            PlayAnimation(LastSample.Clip);
            SetAnimationSeconds(LastSample.Seconds);
            if (ActiveClip < 0 || ListPoseSample.Count < 2 || LastSample.Weight >= 1f)
            {
                return;
            }

            Animated3DModel.AnimationPoseSample FromSample = ListPoseSample[ListPoseSample.Count - 2];
            int FromClip = ListClipName.IndexOf(FromSample.Clip);
            if (FromClip >= 0)
            {
                Character.Motion.SetPose(FromClip, GetMotionFrame(FromClip, FromSample.Seconds), ActiveClip, GetMotionFrame(ActiveClip, LastSample.Seconds), LastSample.Weight);
            }
        }

        public ModelAnimationLayer CreateAnimationLayer(string AnimationName, List<int> ListNodeIndex)
        {
            int Clip = ListClipName.IndexOf(AnimationName);
            if (Clip < 0)
            {
                return Model.CreateAnimationLayer(AnimationName, ListNodeIndex);
            }

            return Model.CreateAnimationLayer(Model.AnimationNames[Clip], ListNodeIndex);
        }

        public void SetAnimationLayers(List<ModelAnimationLayer> ListLayer)
        {
            Model.SetAnimationLayers(ListLayer);
        }

        public List<int> GetAttachedNodes(List<string> ListNodeName)
        {
            return Model.GetAttachedNodes(ListNodeName);
        }

        public List<string> GetNodeNames()
        {
            return Model.GetNodeNames();
        }

        public int GetHoldingNode(int NodeIndex)
        {
            return Model.GetHoldingNode(NodeIndex);
        }

        public Matrix GetNodeModelTransform(int NodeIndex)
        {
            Character.Motion.Pose(Character.Model);
            return Model.GetNodeModelTransform(NodeIndex);
        }

        public List<string> GetMaterialNames()
        {
            return Model.GetMaterialNames();
        }

        /// <summary>
        /// The faces are the game's own: its texture animations draw them.
        /// </summary>
        public void SetMaterialTextures(IReadOnlyDictionary<int, Texture2D> DicTexture)
        {
        }

        public void SetMaterialSamples(IReadOnlyDictionary<int, ModelMaterialSample> DicSample)
        {
        }
    }
}
