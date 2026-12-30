using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character of the game lent to a scene of the scene editor: the scene poses and places it, the game draws it with its light, its shadow and
    /// its cloths. Its name in the scene is the pack and the cfg a script loads, such as "gedit/s04/chara/e211.chr|e211p73a.cfg"; cfgs of motions
    /// loaded over it follow after a " + ". Two characters of the same cfgs differ by what follows a " #". Its clips are the motions of them all, by
    /// the numbers the scripts give them. A " @light 20 20 20" after its cfgs adds to the ambient light it takes (_SET_AMBIENT). An object without
    /// motions, such as an item held up, is named by its model's file: "Bright Sky/Models/dun/item/main_data/food1.mds.glb". One whose copy is named
    /// "silent" (" #silent") makes no steps, as those _SET_NPC_FOOT_SOUND(0) names.
    /// </summary>
    public class EditedSceneCharacter : IPosedModel
    {
        public const string SetSeparator = " + ";
        public const string CopySeparator = " #";
        public const string LightSeparator = " @light ";
        public const string SilentCopyName = "silent";
        public const char ConfigSeparator = '|';

        /// <summary>
        /// A character that comes this far in one tick was put there: its cloths start again from rest.
        /// </summary>
        private const float JumpDistance = 20f;

        private const char NumberEnd = ' ';
        private const string NumberFormat = "00";

        public readonly DungeonEventCharacter Character;

        /// <summary>
        /// The light its World Name adds to it.
        /// </summary>
        public readonly Vector3 OwnLight;

        /// <summary>
        /// Its World Name takes its steps away.
        /// </summary>
        public bool IsSilent;
        private readonly List<string> ListClipName;
        private readonly List<int> ListClipSet;
        private readonly List<int> ListClipMotion;

        /// <summary>
        /// The clip that plays and where it stands, for a pose of one clip.
        /// </summary>
        private int ActiveClip;
        private double ActiveSeconds;

        /// <summary>
        /// Where the character stood when its cloths last moved.
        /// </summary>
        private Vector3 LastPosition;
        private bool WasDrawn;

        public EditedSceneCharacter(DungeonEventCharacter Character)
        {
            this.Character = Character;
            OwnLight = Character.AmbientOffset;
            IsSilent = false;
            Character.IsPosedByScene = true;
            ListClipName = new List<string>();
            ListClipSet = new List<int>();
            ListClipMotion = new List<int>();
            ActiveClip = -1;
            ActiveSeconds = 0d;
            LastPosition = Vector3.Zero;
            WasDrawn = false;
            for (int S = 0; S < Character.SetCount; ++S)
            {
                CharacterModel SetModel = Character.GetSetModel(S);
                for (int M = 0; M < SetModel.MotionCount; ++M)
                {
                    ListClipName.Add(GetClipName(SetModel.PosedModel.AnimationNames[M], M, Character.GetFirstMotion(S)));
                    ListClipSet.Add(S);
                    ListClipMotion.Add(M);
                }
            }
        }

        /// <summary>
        /// A motion's name with the number the scripts give it: "02 walk" of a cfg whose motions start at 100 is "102 walk".
        /// </summary>
        public static string GetClipName(string MotionName, int Motion, int FirstMotion)
        {
            int NumberLength = MotionName.IndexOf(NumberEnd);
            string Label = string.Empty;
            if (NumberLength >= 0)
            {
                Label = MotionName.Substring(NumberLength);
            }

            return (FirstMotion + Motion).ToString(NumberFormat, CultureInfo.InvariantCulture) + Label;
        }

        /// <summary>
        /// Reads the light a World Name adds and takes it off the name. A name without one gives none.
        /// </summary>
        public static Vector3 TakeLight(ref string WorldName)
        {
            int LightIndex = WorldName.IndexOf(LightSeparator);
            if (LightIndex < 0)
            {
                return Vector3.Zero;
            }

            string[] ArrayLight = WorldName.Substring(LightIndex + LightSeparator.Length).Split(' ');
            WorldName = WorldName.Substring(0, LightIndex);
            float Red;
            float Green;
            float Blue;
            if (ArrayLight.Length != 3 || !float.TryParse(ArrayLight[0], NumberStyles.Float, CultureInfo.InvariantCulture, out Red)
                || !float.TryParse(ArrayLight[1], NumberStyles.Float, CultureInfo.InvariantCulture, out Green)
                || !float.TryParse(ArrayLight[2], NumberStyles.Float, CultureInfo.InvariantCulture, out Blue))
            {
                return Vector3.Zero;
            }

            return new Vector3(Red, Green, Blue);
        }

        /// <summary>
        /// Takes the place the scene gives the character on the frame drawn.
        /// </summary>
        public void Place(Vector3 Position, Quaternion Rotation, Vector3 Scale, float Opacity)
        {
            Character.Position = Position;
            Character.Rotation = GetTurns(Matrix.CreateFromQuaternion(Rotation));
            Character.Scale = Scale;
            Character.IsDrawn = Opacity > 0f && Scale != Vector3.Zero;
            Character.AmbientAlpha = DungeonEventCharacter.NoAmbientAlpha;
            if (Opacity < 1f)
            {
                Character.AmbientAlpha = Opacity * DungeonEventCharacter.OpaqueAmbientAlpha;
            }
        }

        /// <summary>
        /// The cloths move with the character, and its eyes and mouth, for the ticks since the last picture.
        /// </summary>
        public void StepCloths(DungeonWind Wind, int Ticks)
        {
            if (Character.IsDrawn && (!WasDrawn || Vector3.Distance(LastPosition, Character.Position) > JumpDistance))
            {
                Character.ClearCloths();
            }

            for (int T = 0; T < Ticks && Character.IsDrawn; ++T)
            {
                Character.StepTextures();
                Character.StepCloths(Wind);
            }

            WasDrawn = Character.IsDrawn;
            LastPosition = Character.Position;
        }

        /// <summary>
        /// The turns about X, Y and Z, made in that order, that give a rotation: those of a script's character.
        /// </summary>
        public static Vector3 GetTurns(Matrix Rotation)
        {
            float SinY = -Rotation.M13;
            float TurnY = (float)Math.Asin(MathHelper.Clamp(SinY, -1f, 1f));
            if (Math.Abs(SinY) > 0.999999f)
            {
                // X and Z turn about the same axis: Z keeps still.
                return new Vector3((float)Math.Atan2(-Rotation.M32, Rotation.M22), TurnY, 0f);
            }

            return new Vector3((float)Math.Atan2(Rotation.M23, Rotation.M33), TurnY, (float)Math.Atan2(Rotation.M12, Rotation.M11));
        }

        private IPosedModel ActiveModel
        {
            get
            {
                return Character.ActiveModel.PosedModel;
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

            return Character.GetSetModel(ListClipSet[Clip]).GetMotionDuration(ListClipMotion[Clip]);
        }

        public void PlayAnimation(string Name)
        {
            ActiveClip = ListClipName.IndexOf(Name);
            if (ActiveClip >= 0)
            {
                Character.ShowMotionSet(ListClipSet[ActiveClip]);
            }
        }

        public void StopAnimation()
        {
            ActiveClip = -1;
        }

        public void SetAnimationSeconds(double Seconds)
        {
            ActiveSeconds = Seconds;
            Character.ListScenePose.Clear();
            if (ActiveClip >= 0)
            {
                Character.ListScenePose.Add(new EditedScenePose(ListClipMotion[ActiveClip], (float)Seconds, 1f));
            }

            Character.Pose();
        }

        /// <summary>
        /// A blend, from the pose of the first clip to that of the last. Motions of two sets do not blend, as in the game.
        /// </summary>
        public void SetAnimationPoseSequence(List<Animated3DModel.AnimationPoseSample> ListPoseSample)
        {
            if (ListPoseSample.Count == 0)
            {
                return;
            }

            Animated3DModel.AnimationPoseSample LastSample = ListPoseSample[ListPoseSample.Count - 1];
            PlayAnimation(LastSample.Clip);
            ActiveSeconds = LastSample.Seconds;
            Character.ListScenePose.Clear();
            foreach (Animated3DModel.AnimationPoseSample ActiveSample in ListPoseSample)
            {
                int Clip = ListClipName.IndexOf(ActiveSample.Clip);
                if (Clip >= 0 && ActiveClip >= 0 && ListClipSet[Clip] == ListClipSet[ActiveClip])
                {
                    Character.ListScenePose.Add(new EditedScenePose(ListClipMotion[Clip], (float)ActiveSample.Seconds, ActiveSample.Weight));
                }
            }

            Character.Pose();
        }

        public ModelAnimationLayer CreateAnimationLayer(string AnimationName, List<int> ListNodeIndex)
        {
            int Clip = ListClipName.IndexOf(AnimationName);
            if (Clip < 0)
            {
                return ActiveModel.CreateAnimationLayer(AnimationName, ListNodeIndex);
            }

            IPosedModel ClipModel = Character.GetSetModel(ListClipSet[Clip]).PosedModel;
            return ClipModel.CreateAnimationLayer(ClipModel.AnimationNames[ListClipMotion[Clip]], ListNodeIndex);
        }

        public void SetAnimationLayers(List<ModelAnimationLayer> ListLayer)
        {
            ActiveModel.SetAnimationLayers(ListLayer);
        }

        public List<int> GetAttachedNodes(List<string> ListNodeName)
        {
            return ActiveModel.GetAttachedNodes(ListNodeName);
        }

        public List<string> GetNodeNames()
        {
            return ActiveModel.GetNodeNames();
        }

        public int GetHoldingNode(int NodeIndex)
        {
            return ActiveModel.GetHoldingNode(NodeIndex);
        }

        public Matrix GetNodeModelTransform(int NodeIndex)
        {
            return ActiveModel.GetNodeModelTransform(NodeIndex);
        }

        public List<string> GetMaterialNames()
        {
            return ActiveModel.GetMaterialNames();
        }

        /// <summary>
        /// The faces a scene gives the character are on every model of it: the same materials, whatever its motion.
        /// </summary>
        public void SetMaterialTextures(IReadOnlyDictionary<int, Texture2D> DicTexture)
        {
            Character.IsTexturedByScene = DicTexture != null && DicTexture.Count > 0;
            for (int S = 0; S < Character.SetCount; ++S)
            {
                Character.GetSetModel(S).SetMaterialTextures(DicTexture);
            }
        }

        /// <summary>
        /// The materials' opacity and offsets stay the game's.
        /// </summary>
        public void SetMaterialSamples(IReadOnlyDictionary<int, ModelMaterialSample> DicSample)
        {
        }
    }
}
