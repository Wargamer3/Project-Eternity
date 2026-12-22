using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The texture animations of a character of the attract movie (its cfg's TEX_ANIME groups, TexAnimeOn and TextureAnime): the pictures they paint
    /// are worn by each of its models, the one it was made with and those its added motions play on.
    /// </summary>
    public class OpeningTextureAnimation
    {
        private readonly MonsterTextureAnimator Animator;
        private readonly List<MonsterTextureStroke> ListStroke;
        private readonly List<CharacterModel> ListModel;
        private readonly List<DungeonMonsterTextures> ListTextures;

        public OpeningTextureAnimation(GraphicsDevice g, DungeonEventModel Definition, List<CharacterModel> ListWearer, List<string> ListLoadError)
        {
            Animator = new MonsterTextureAnimator(Definition.ListTextureGroup);
            ListStroke = new List<MonsterTextureStroke>();
            ListModel = new List<CharacterModel>();
            ListTextures = new List<DungeonMonsterTextures>();
            Dictionary<string, MonsterPicture> DicPictureByName = new Dictionary<string, MonsterPicture>();
            foreach (MonsterTextureGroup ActiveGroup in Definition.ListTextureGroup)
            {
                foreach (MonsterTextureFrame ActiveFrame in ActiveGroup.ListFrame)
                {
                    LoadPicture(g, Definition, ActiveFrame.SourceName, DicPictureByName, ListLoadError);
                    LoadPicture(g, Definition, ActiveFrame.DestinationName, DicPictureByName, ListLoadError);
                }
            }

            foreach (CharacterModel Wearer in ListWearer)
            {
                DungeonMonsterTextures NewTextures = new DungeonMonsterTextures(g, Wearer, DicPictureByName, Definition.ListTextureGroup);
                if (NewTextures.HasCanvases)
                {
                    ListModel.Add(Wearer);
                    ListTextures.Add(NewTextures);
                }
                else
                {
                    NewTextures.Dispose();
                }
            }
        }

        /// <summary>
        /// Whether a model wears any picture the animations paint.
        /// </summary>
        public bool IsWorn
        {
            get
            {
                return ListTextures.Count > 0;
            }
        }

        /// <summary>
        /// TexAnimeOn.
        /// </summary>
        public void Enable(int Animation)
        {
            Animator.Enable(Animation);
        }

        /// <summary>
        /// TextureAnime, once a tick the character is drawn.
        /// </summary>
        public void Step()
        {
            Animator.Step(ListStroke);
            for (int M = 0; M < ListModel.Count; ++M)
            {
                ListTextures[M].Paint(ListStroke);
                ListModel[M].SetMaterialTextures(ListTextures[M].DicTexture);
            }
        }

        public void Release()
        {
            for (int M = 0; M < ListModel.Count; ++M)
            {
                ListModel[M].SetMaterialTextures(null);
                ListTextures[M].Dispose();
            }

            ListModel.Clear();
            ListTextures.Clear();
        }

        private static void LoadPicture(GraphicsDevice g, DungeonEventModel Definition, string PictureName, Dictionary<string, MonsterPicture> DicPictureByName,
            List<string> ListLoadError)
        {
            if (DicPictureByName.ContainsKey(PictureName))
            {
                return;
            }

            string PicturePath = BrightSkyContent.GetMapCharacterPicturePath(Definition.PackPath, Definition.ConfigName, PictureName);
            MonsterPicture LoadedPicture = MonsterPicture.Load(g, PicturePath);
            if (LoadedPicture == null)
            {
                ListLoadError.Add("Missing picture " + PicturePath);
                return;
            }

            DicPictureByName.Add(PictureName, LoadedPicture);
        }
    }
}
