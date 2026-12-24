using System.ComponentModel;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Scene;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    /// <summary>
    /// The 3D portrait of a speaker. In a cinematic, its mouth follows the voice of the line on screen; without a voice, the face stays at rest.
    /// </summary>
    public class TalkingSceneTimeline : SceneTimeline
    {
        private const string TimelineType = "Talking 3D Scene";

        private readonly CinematicPlayback Owner;
        private ContentManager Content;
        private string ShownTexture;
        private string _FaceMaterialName;
        private string _RestTexture;
        private string _ClosedMouthTexture;
        private string _HalfOpenMouthTexture;
        private string _OpenMouthTexture;

        public TalkingSceneTimeline()
            : base(TimelineType)
        {
            ShownTexture = string.Empty;
            _FaceMaterialName = string.Empty;
            _RestTexture = string.Empty;
            _ClosedMouthTexture = string.Empty;
            _HalfOpenMouthTexture = string.Empty;
            _OpenMouthTexture = string.Empty;
        }

        public TalkingSceneTimeline(CinematicPlayback Owner)
            : this()
        {
            this.Owner = Owner;
        }

        private TalkingSceneTimeline(BinaryReader BR, CinematicPlayback Owner, ContentManager Content)
            : base(BR, Content, TimelineType)
        {
            this.Owner = Owner;
            this.Content = Content;
            ShownTexture = string.Empty;
            _FaceMaterialName = BR.ReadString();
            _RestTexture = BR.ReadString();
            _ClosedMouthTexture = BR.ReadString();
            _HalfOpenMouthTexture = BR.ReadString();
            _OpenMouthTexture = BR.ReadString();
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new TalkingSceneTimeline(BR, Owner, Content);
        }

        protected override void DoSave(BinaryWriter BW)
        {
            base.DoSave(BW);

            BW.Write(_FaceMaterialName);
            BW.Write(_RestTexture);
            BW.Write(_ClosedMouthTexture);
            BW.Write(_HalfOpenMouthTexture);
            BW.Write(_OpenMouthTexture);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            TalkingSceneTimeline NewScene = new TalkingSceneTimeline(Owner);

            CopySceneSettingsTo(NewScene, ActiveLayer);
            NewScene.Content = Content;
            NewScene._FaceMaterialName = _FaceMaterialName;
            NewScene._RestTexture = _RestTexture;
            NewScene._ClosedMouthTexture = _ClosedMouthTexture;
            NewScene._HalfOpenMouthTexture = _HalfOpenMouthTexture;
            NewScene._OpenMouthTexture = _OpenMouthTexture;

            return NewScene;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListNewScene = new List<VisibleTimeline>();
            TalkingSceneTimeline NewScene = new TalkingSceneTimeline();
            NewScene.Content = ActiveAnimation.Content;
            if (NewScene.PickEditorScene(ActiveAnimation, ActiveLayer, KeyFrame, MousePosition))
            {
                ListNewScene.Add(NewScene);
            }

            return ListNewScene;
        }

        public override void OnAnimationEditorLoad(AnimationClass ActiveAnimation)
        {
            base.OnAnimationEditorLoad(ActiveAnimation);
            Content = ActiveAnimation.Content;
        }
#endif

        public override void SpawnItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            Content = ActiveAnimation.Content;
            base.SpawnItem(ActiveAnimation, ActiveLayer, KeyFrame);
        }

        public override void LoadResources(GraphicsDevice Graphics)
        {
            base.LoadResources(Graphics);

            LoadFaceTexture(_RestTexture);
            // Only a cinematic moves the mouth.
            if (Owner != null)
            {
                LoadFaceTexture(_ClosedMouthTexture);
                LoadFaceTexture(_HalfOpenMouthTexture);
                LoadFaceTexture(_OpenMouthTexture);
            }
        }

        private void LoadFaceTexture(string TexturePath)
        {
            if (TexturePath.Length > 0)
            {
                Content.Load<Texture2D>(TexturePath);
            }
        }

        public override void Draw3D(CustomSpriteBatch g, bool IsInEditMode, Matrix Transform, Matrix WorldViewProjection)
        {
            string FaceTexture = GetFaceTexture();
            if (FaceTexture.Length > 0 && _FaceMaterialName.Length > 0 && FaceTexture != ShownTexture)
            {
                ShowTextureOnMaterial(_FaceMaterialName, Content.Load<Texture2D>(FaceTexture));
                ShownTexture = FaceTexture;
            }

            base.Draw3D(g, IsInEditMode, Transform, WorldViewProjection);
        }

        private string GetFaceTexture()
        {
            if (Owner == null)
            {
                return _RestTexture;
            }

            switch (Owner.GetVoiceMouthShape())
            {
                case VoiceMouthMovement.MouthShapes.Closed:
                    return _ClosedMouthTexture;

                case VoiceMouthMovement.MouthShapes.HalfOpen:
                    return _HalfOpenMouthTexture;

                case VoiceMouthMovement.MouthShapes.Open:
                    return _OpenMouthTexture;

                default:
                    return _RestTexture;
            }
        }

        #region Properties

        [Category("Talking Face")]
        [Description("Name of the model material that shows the face.")]
        [DefaultValue("")]
        public string FaceMaterialName
        {
            get
            {
                return _FaceMaterialName;
            }
            set
            {
                _FaceMaterialName = value;
            }
        }

        [Category("Talking Face")]
        [Description("Texture asset under Content, without extension, of the face while nothing is heard.")]
        [DefaultValue("")]
        public string RestTexture
        {
            get
            {
                return _RestTexture;
            }
            set
            {
                _RestTexture = value;
            }
        }

        [Category("Talking Face")]
        [Description("Texture asset under Content, without extension, of the face with the mouth closed between two syllables.")]
        [DefaultValue("")]
        public string ClosedMouthTexture
        {
            get
            {
                return _ClosedMouthTexture;
            }
            set
            {
                _ClosedMouthTexture = value;
            }
        }

        [Category("Talking Face")]
        [Description("Texture asset under Content, without extension, of the face with the mouth half open, shown while it opens or closes.")]
        [DefaultValue("")]
        public string HalfOpenMouthTexture
        {
            get
            {
                return _HalfOpenMouthTexture;
            }
            set
            {
                _HalfOpenMouthTexture = value;
            }
        }

        [Category("Talking Face")]
        [Description("Texture asset under Content, without extension, of the face with the mouth open.")]
        [DefaultValue("")]
        public string OpenMouthTexture
        {
            get
            {
                return _OpenMouthTexture;
            }
            set
            {
                _OpenMouthTexture = value;
            }
        }

        #endregion
    }
}
