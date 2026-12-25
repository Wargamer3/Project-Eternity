using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character a story event brings with its own model (_LOAD_CHARA), or a party member in the clothes and motions of the event (_LOAD_MOTION).
    /// </summary>
    public class StoryEventCharacter : StoryEventObject
    {
        /// <summary>
        /// The frame a character's sounds come from (its first entry object, at the hips).
        /// </summary>
        private const string SoundNodeName = "hip_trans";

        /// <summary>
        /// The game's shadows fall to a plane this far under the character.
        /// </summary>
        public const float ShadowDrop = 20f;

        public const int NoFootSound = -1;

        public readonly CharacterModel Model;
        public readonly ActionMotion Motion;

        /// <summary>
        /// The model its shadow is cast with, null when it has none.
        /// </summary>
        public readonly ActionShadow Shadow;

        private readonly ActionSoundCues SoundCues;
        private readonly MonsterTextureAnimator TextureAnimator;
        private readonly DungeonMonsterTextures Textures;
        private readonly List<string> ListTextureGroupName;
        private readonly List<MonsterTextureStroke> ListStroke;
        private readonly List<string> ListHiddenNode;
        private readonly List<string> ListTurnedNode;
        private readonly string FootSoundBank;
        private readonly string BattleSoundBank;
        private readonly float BodyHeight;
        private readonly string TargetNodeName;

        private string SoundBank;
        private int FootSound;
        private bool HasShadow;
        private bool IsModelShown;
        private StoryEventObject Parent;
        private string ParentNodeName;

        /// <summary>
        /// How much of it is seen, and how much more or less each tick.
        /// </summary>
        private float Opacity;
        private float FadeSpeed;

        private bool IsLit;

        /// <summary>
        /// One of the people of the map the picture does not show.
        /// </summary>
        public bool IsOutOfView;
        private Vector3 LightColor;

        /// <summary>
        /// Model and Shadow stay with the caller, for the next event with the character. DicPictureByName holds the pictures its faces are drawn from.
        /// </summary>
        public StoryEventCharacter(GraphicsDevice g, StoryEventPack Pack, CharacterModel Model, ActionShadow Shadow,
            Dictionary<string, MonsterPicture> DicPictureByName, string FootSoundBank, string BattleSoundBank)
        {
            this.Model = Model;
            this.Shadow = Shadow;
            this.FootSoundBank = FootSoundBank;
            this.BattleSoundBank = BattleSoundBank;
            Scale = Pack.Scale;
            BodyHeight = Pack.BodyHeight;
            TargetNodeName = Pack.TargetNodeName;
            Motion = new ActionMotion(Pack.ListMotion, Pack.ListMotionName);
            SoundCues = new ActionSoundCues(Pack.ListSoundCue);
            TextureAnimator = new MonsterTextureAnimator(Pack.ListTextureGroup);
            Textures = new DungeonMonsterTextures(g, Model, DicPictureByName, Pack.ListTextureGroup);
            ListTextureGroupName = Pack.ListTextureGroupName;
            ListStroke = new List<MonsterTextureStroke>();
            ListHiddenNode = new List<string>();
            ListTurnedNode = new List<string>();
            SoundBank = string.Empty;
            FootSound = NoFootSound;
            HasShadow = true;
            IsModelShown = true;
            Parent = null;
            ParentNodeName = string.Empty;
            Opacity = 1f;
            FadeSpeed = 0f;
            IsLit = true;
            IsOutOfView = false;
            LightColor = new Vector3(CharacterModel.FullIntensity);
            Model.ShowAllNodes();
        }

        /// <summary>
        /// CEohMother::SetMotion: a step of its own also starts the motion at once, from its first frame.
        /// </summary>
        public override void SetMotion(string MotionName, int Flags, float StepRate)
        {
            Motion.SetMotion(MotionName, Flags);
            if (StepRate == OwnStep)
            {
                return;
            }

            Motion.NormalDrive();
            Motion.StepRate = StepRate;
            int MotionIndex = Motion.GetMotionIndex(Motion.NowMotionName);
            if (MotionIndex != ActionMotion.NoMotion)
            {
                Motion.Frame = Motion.GetMotion(MotionIndex).Start;
            }
        }

        public override void ResetMotion()
        {
            Motion.ResetMotion();
        }

        public override void DriveMotion()
        {
            Motion.NormalDrive();
        }

        public override void SetMotionBlend(float BlendSpeed)
        {
            Motion.SetBlendSpeed(BlendSpeed);
        }

        public override void SetMotionTime(float Time)
        {
            Motion.SetTime(Time);
        }

        public override void SetMotionStep(float StepRate)
        {
            Motion.StepRate = StepRate;
        }

        public override bool CheckMotionEnd()
        {
            return Motion.CheckMotionEnd();
        }

        public override bool IsMotionOver()
        {
            return Motion.Status == ActionMotion.StatusNone || Motion.Status == ActionMotion.StatusEnd;
        }

        public override float GetMotionProgress()
        {
            return Motion.FrameRatio;
        }

        public override string GetMotionName()
        {
            return Motion.NowMotionName;
        }

        public override void SetTextureAnimation(string GroupName, bool IsPlaying)
        {
            int Group = ListTextureGroupName.IndexOf(GroupName);
            if (Group < 0)
            {
                return;
            }

            if (IsPlaying)
            {
                TextureAnimator.Enable(Group);
            }
            else
            {
                TextureAnimator.Disable(Group);
            }
        }

        /// <summary>
        /// The texture animations by their places in the character's cfg, for a scene of the scene editor.
        /// </summary>
        public int TextureAnimationCount
        {
            get
            {
                return ListTextureGroupName.Count;
            }
        }

        public bool IsTextureAnimationPlaying(int Group)
        {
            return TextureAnimator.IsEnabled(Group);
        }

        public void SetTextureAnimation(int Group, bool IsPlaying)
        {
            SetTextureAnimation(ListTextureGroupName[Group], IsPlaying);
        }

        /// <summary>
        /// Its eyes and its mouth go on for a tick; a scene of the scene editor does the rest.
        /// </summary>
        public void StepTextures()
        {
            TextureAnimator.Step(ListStroke);
            Textures.Paint(ListStroke);
        }

        /// <summary>
        /// The parts a scene of the scene editor leaves out of the model.
        /// </summary>
        public void SetHiddenNodes(List<string> ListNodeName)
        {
            ListHiddenNode.Clear();
            foreach (string NodeName in ListNodeName)
            {
                ListHiddenNode.Add(Model.FindCodedNodeName(NodeName));
            }

            Model.SetHiddenNodes(ListHiddenNode);
        }

        public override void StopTextureAnimations()
        {
            for (int G = 0; G < ListTextureGroupName.Count; ++G)
            {
                TextureAnimator.Disable(G);
            }
        }

        public override void SetNodeShown(string NodeName, bool IsNodeShown)
        {
            string FoundNodeName = Model.FindCodedNodeName(NodeName);
            ListHiddenNode.Remove(FoundNodeName);
            if (!IsNodeShown)
            {
                ListHiddenNode.Add(FoundNodeName);
            }

            Model.SetHiddenNodes(ListHiddenNode);
        }

        public override bool IsNodeShown(string NodeName)
        {
            return !ListHiddenNode.Contains(Model.FindCodedNodeName(NodeName));
        }

        public override void SetShadow(bool HasShadow)
        {
            this.HasShadow = HasShadow;
        }

        public override void SetModelShown(bool IsModelShown)
        {
            this.IsModelShown = IsModelShown;
        }

        public override void Show(bool IsShown, float FadeSpeed)
        {
            this.FadeSpeed = 0f;
            Opacity = 1f;
            this.IsShown = IsShown || FadeSpeed > 0f;
            if (FadeSpeed > 0f && IsShown)
            {
                Opacity = 0f;
                this.FadeSpeed = FadeSpeed;
            }
            else if (FadeSpeed > 0f)
            {
                this.FadeSpeed = -FadeSpeed;
            }
        }

        public void SetOpacity(float Opacity)
        {
            this.Opacity = Opacity;
        }

        public override void SetLight(bool IsLit, Vector3 LightColor)
        {
            this.IsLit = IsLit;
            this.LightColor = LightColor;
        }

        public override void SetFootSound(int FootSound)
        {
            this.FootSound = FootSound;
        }

        public override void SetSoundBank(string SoundBank)
        {
            this.SoundBank = SoundBank;
        }

        public override void SetParent(StoryEventObject Parent, string ParentNodeName)
        {
            this.Parent = Parent;
            this.ParentNodeName = ParentNodeName;
        }

        /// <summary>
        /// Who held it is made anew, with more motions: it stays in the same hand.
        /// </summary>
        public void ReplaceParent(StoryEventObject OldParent, StoryEventObject NewParent)
        {
            if (Parent == OldParent)
            {
                Parent = NewParent;
            }
        }

        public override void TurnNode(string NodeName, Vector3 NodeRotation)
        {
            if (!ListTurnedNode.Contains(NodeName))
            {
                ListTurnedNode.Add(NodeName);
            }

            Model.SetNodeTurn(NodeName, NodeRotation);
        }

        public override Matrix GetNodeWorld(string NodeName)
        {
            Motion.Pose(Model);
            return Model.GetNodeMatrix(NodeName) * GetDrawnWorld();
        }

        public override bool HasMotion(string MotionName)
        {
            return Motion.GetMotionIndex(MotionName) != ActionMotion.NoMotion;
        }

        public override float GetBodyHeight()
        {
            return BodyHeight;
        }

        public override bool GetTargetPosition(out Vector3 TargetPosition)
        {
            TargetPosition = GetPosition();
            if (TargetNodeName == string.Empty)
            {
                return false;
            }

            TargetPosition = GetNodeWorld(TargetNodeName).Translation;
            return true;
        }

        /// <summary>
        /// How high the model stands.
        /// </summary>
        public float GetRestHeight()
        {
            return Model.RestBox.Max.Y;
        }

        /// <summary>
        /// Where the character is drawn: from its own position, or hanging from the frame it is attached to.
        /// </summary>
        public Matrix GetDrawnWorld()
        {
            if (Parent == null)
            {
                return GetWorld();
            }

            return GetWorld() * Parent.GetNodeWorld(ParentNodeName);
        }

        public bool IsDrawn
        {
            get
            {
                return IsActive && IsShown;
            }
        }

        public bool IsCastingShadow
        {
            get
            {
                return IsDrawn && HasShadow && Shadow != null;
            }
        }

        /// <summary>
        /// CCharacter2::Step: a character out of sight does not move on. Its sounds play before its motion advances.
        /// </summary>
        public override void Step(ActionSounds Sounds)
        {
            if (!IsDrawn)
            {
                return;
            }

            StepFade();
            SoundCues.Step(Motion, true, GetSoundPosition(), Sounds, SoundBank, BattleSoundBank, FootSoundBank, FootSound);
            Motion.NormalDrive();
            StepTextures();
        }

        private void StepFade()
        {
            Opacity += FadeSpeed;
            if (FadeSpeed > 0f && Opacity >= 1f)
            {
                Opacity = 1f;
                FadeSpeed = 0f;
            }
            else if (FadeSpeed < 0f && Opacity <= 0f)
            {
                Opacity = 0f;
                FadeSpeed = 0f;
                IsShown = false;
            }
        }

        private Vector3 GetSoundPosition()
        {
            if (Parent == null && !Model.HasNode(SoundNodeName))
            {
                return GetPosition();
            }

            return GetNodeWorld(SoundNodeName).Translation;
        }

        public void PoseShadow()
        {
            Matrix World = GetDrawnWorld();
            Motion.Pose(Model);
            Shadow.Pose(World);
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            if (!IsDrawn || !IsModelShown)
            {
                return;
            }

            Matrix World = GetDrawnWorld();
            Motion.Pose(Model);
            Model.SetMaterialTextures(Textures.DicTexture);
            if (IsLit)
            {
                Model.SetLighting(Lighting, Lighting.Ambient, World);
            }
            else
            {
                Model.SetUnlit();
            }

            Model.SetColor(LightColor);
            Model.FaceCamera(World, View);
            Model.Draw(g, gameTime, ModelEffect, View, Projection, World, Opacity);
            Model.SetColor(new Vector3(CharacterModel.FullIntensity));
        }

        /// <summary>
        /// The model goes back as it came to its owner.
        /// </summary>
        public override void Dispose()
        {
            foreach (string TurnedNodeName in ListTurnedNode)
            {
                Model.SetNodeTurn(TurnedNodeName, Vector3.Zero);
            }

            Textures.Dispose();
        }
    }
}
