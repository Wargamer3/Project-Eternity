using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A 3D scene whose model shows the battle's own cards: the animated creature's card, the presented item and the player's book cover.</summary>
    public class SorcererStreetSceneTimeline : SceneTimeline
    {
        private const string TimelineType = "Sorcerer Street 3D Scene";

        private AnimationScreen Owner;
        private string _CreatureCardMaterialName;
        private string _PresentedItemMaterialName;
        private List<string> _ListBookSurfaceMaterialName;

        public SorcererStreetSceneTimeline()
            : base(TimelineType)
        {
            _CreatureCardMaterialName = "";
            _PresentedItemMaterialName = "";
            _ListBookSurfaceMaterialName = new List<string>();
        }

        public SorcererStreetSceneTimeline(AnimationScreen Owner, ContentManager Content)
            : this()
        {
            this.Owner = Owner;
        }

        private SorcererStreetSceneTimeline(BinaryReader BR, ContentManager Content)
            : base(BR, Content, TimelineType)
        {
            _CreatureCardMaterialName = BR.ReadString();
            _PresentedItemMaterialName = BR.ReadString();

            int BookSurfaceCount = BR.ReadInt32();
            _ListBookSurfaceMaterialName = new List<string>(BookSurfaceCount);
            for (int S = 0; S < BookSurfaceCount; S++)
            {
                _ListBookSurfaceMaterialName.Add(BR.ReadString());
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            SorcererStreetSceneTimeline LoadedScene = new SorcererStreetSceneTimeline(BR, Content);
            LoadedScene.Owner = Owner;
            return LoadedScene;
        }

        protected override void DoSave(BinaryWriter BW)
        {
            base.DoSave(BW);

            BW.Write(_CreatureCardMaterialName);
            BW.Write(_PresentedItemMaterialName);

            BW.Write(_ListBookSurfaceMaterialName.Count);
            foreach (string SavedMaterialName in _ListBookSurfaceMaterialName)
            {
                BW.Write(SavedMaterialName);
            }
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            SorcererStreetSceneTimeline NewScene = new SorcererStreetSceneTimeline();

            CopySceneSettingsTo(NewScene, ActiveLayer);
            NewScene.Owner = Owner;
            NewScene._CreatureCardMaterialName = _CreatureCardMaterialName;
            NewScene._PresentedItemMaterialName = _PresentedItemMaterialName;
            foreach (string SourceMaterialName in _ListBookSurfaceMaterialName)
            {
                NewScene._ListBookSurfaceMaterialName.Add(SourceMaterialName);
            }

            return NewScene;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListNewScene = new List<VisibleTimeline>();
            SorcererStreetSceneTimeline NewScene = new SorcererStreetSceneTimeline();
            NewScene.Owner = Owner;
            if (NewScene.PickEditorScene(ActiveAnimation, ActiveLayer, KeyFrame, MousePosition))
            {
                ListNewScene.Add(NewScene);
            }

            return ListNewScene;
        }
#endif

        public override void SpawnItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            base.SpawnItem(ActiveAnimation, ActiveLayer, KeyFrame);

            // Without an owner the scene is open in the editor and keeps the model's own textures.
            if (Owner != null)
            {
                ShowBattleCardsOnModel();
            }
        }

        private void ShowBattleCardsOnModel()
        {
            if (_CreatureCardMaterialName.Length > 0)
            {
                ShowTextureOnMaterial(_CreatureCardMaterialName, Owner.AnimatedCreature.Creature.sprCard);
            }

            if (_PresentedItemMaterialName.Length > 0 && Owner.AnimationItem != null)
            {
                ShowTextureOnMaterial(_PresentedItemMaterialName, Owner.AnimationItem.ItemSprite);
            }

            if (_ListBookSurfaceMaterialName.Count > 0 && Owner.DisplayedBook != null)
            {
                BookCoverBinding BookCover = Owner.LoadBookCover();
                for (int S = 0; S < _ListBookSurfaceMaterialName.Count; S++)
                {
                    if (_ListBookSurfaceMaterialName[S].Length > 0 && BookCover.HasSurfaceTexture(S))
                    {
                        ShowTextureOnMaterial(_ListBookSurfaceMaterialName[S], BookCover.GetSurfaceTexture(S));
                    }
                }
            }
        }

        #region Properties

        [Category("Battle Cards")]
        [Description("Name of the model material that shows the animated creature's card. Empty when the model has none.")]
        [DefaultValue("")]
        public string CreatureCardMaterialName
        {
            get
            {
                return _CreatureCardMaterialName;
            }
            set
            {
                _CreatureCardMaterialName = value;
            }
        }

        [Category("Battle Cards")]
        [Description("Name of the model material that shows the item presented by the animation. Empty when the model has none.")]
        [DefaultValue("")]
        public string PresentedItemMaterialName
        {
            get
            {
                return _PresentedItemMaterialName;
            }
            set
            {
                _PresentedItemMaterialName = value;
            }
        }

        [Category("Battle Cards")]
        [Description("Names of the model materials that show the player's book cover, one per cover surface in order. Leave an entry empty to keep the model's own texture.")]
#if !WINDOWS_UAP
        [Editor("System.Windows.Forms.Design.StringCollectionEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public List<string> ListBookSurfaceMaterialName
        {
            get
            {
                return _ListBookSurfaceMaterialName;
            }
            set
            {
                _ListBookSurfaceMaterialName = value;
            }
        }

        #endregion
    }
}
