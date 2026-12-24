using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The texture animations of an event character (CCharacter::tex_anime): its eyes that blink, its mouth that speaks, the water it wears. The
    /// TEX_ANIME groups of its cfg stand after those of the cfgs loaded onto it before, whose records go on in the same groups (LoadCFGFile adds
    /// to them and only keeps on the groups its own file turns on). Its pictures are read and its own copies made as a scene loads it, or the first time a group plays.
    /// </summary>
    public class DungeonEventTextures
    {
        /// <summary>
        /// The cfgs whose folders hold the pictures, the last loaded first.
        /// </summary>
        private readonly List<DungeonEventModel> ListDefinition;
        private readonly List<MonsterTextureGroup> ListGroup;
        private readonly List<MonsterTextureStroke> ListStroke;
        private readonly Dictionary<string, MonsterPicture> DicPictureByName;

        /// <summary>
        /// The pictures of each model of the character, by the array of its materials' names: each model has its own.
        /// </summary>
        private readonly Dictionary<string[], DungeonMonsterTextures> DicTexturesByModel;
        private MonsterTextureAnimator Animator;

        public DungeonEventTextures(DungeonEventModel Definition)
        {
            ListDefinition = new List<DungeonEventModel>();
            ListGroup = new List<MonsterTextureGroup>();
            ListStroke = new List<MonsterTextureStroke>();
            DicPictureByName = new Dictionary<string, MonsterPicture>();
            DicTexturesByModel = new Dictionary<string[], DungeonMonsterTextures>();
            ListDefinition.Add(Definition);
            foreach (MonsterTextureGroup ActiveGroup in Definition.ListTextureGroup)
            {
                MonsterTextureGroup NewGroup = GetGroup(ActiveGroup.Number);
                NewGroup.IsEnabled = ActiveGroup.IsEnabled;
                NewGroup.ListFrame.AddRange(ActiveGroup.ListFrame);
            }

            Animator = new MonsterTextureAnimator(ListGroup);
        }

        /// <summary>
        /// A cfg loaded onto the character before those it has: its records play first in their groups.
        /// </summary>
        public void AddEarlierConfig(DungeonEventModel Definition)
        {
            ListDefinition.Add(Definition);
            if (Definition.ListTextureGroup.Count == 0)
            {
                return;
            }

            foreach (MonsterTextureGroup ActiveGroup in Definition.ListTextureGroup)
            {
                GetGroup(ActiveGroup.Number).ListFrame.InsertRange(0, ActiveGroup.ListFrame);
            }

            Release();
            Animator = new MonsterTextureAnimator(ListGroup);
        }

        public bool IsEnabled(int Group)
        {
            return Animator.IsEnabled(Group);
        }

        /// <summary>
        /// TexAnimeOn and TexAnimeOff.
        /// </summary>
        public void SetEnabled(int Group, bool IsEnabled)
        {
            if (IsEnabled)
            {
                Animator.Enable(Group);
            }
            else
            {
                Animator.Disable(Group);
            }
        }

        /// <summary>
        /// ClearTexAnime.
        /// </summary>
        public void DisableAll()
        {
            for (int G = 0; G < MonsterTextureGroup.GroupCount; ++G)
            {
                Animator.Disable(G);
            }
        }

        /// <summary>
        /// The groups the character's own cfg turns on play from their start, the others stop: its file loaded again (EdLoadMainChara).
        /// </summary>
        public void Restart()
        {
            DisableAll();
            foreach (MonsterTextureGroup ActiveGroup in ListDefinition[0].ListTextureGroup)
            {
                if (ActiveGroup.IsEnabled)
                {
                    Animator.Enable(ActiveGroup.Number);
                }
            }
        }

        /// <summary>
        /// TextureAnime, once a tick the character is drawn.
        /// </summary>
        public void Step()
        {
            if (ListGroup.Count > 0)
            {
                Animator.Step(ListStroke);
            }
        }

        /// <summary>
        /// Reads the pictures for a model of the character, given by the names of its materials, before a group plays, as the character loads: read as it first speaks, they would hold
        /// the scene for a few frames.
        /// </summary>
        public void Prepare(GraphicsDevice g, string[] ArrayMaterialName)
        {
            if (ListGroup.Count > 0 && !DicTexturesByModel.ContainsKey(ArrayMaterialName))
            {
                LoadPictures(g);
                DicTexturesByModel.Add(ArrayMaterialName, new DungeonMonsterTextures(g, ArrayMaterialName, DicPictureByName, ListGroup));
            }
        }

        /// <summary>
        /// The pictures to draw a model of the character with, by material index, as the last step left them; null while nothing plays on it.
        /// </summary>
        public Dictionary<int, Texture2D> GetTextures(GraphicsDevice g, string[] ArrayMaterialName)
        {
            if (ListStroke.Count == 0)
            {
                return null;
            }

            Prepare(g, ArrayMaterialName);
            DungeonMonsterTextures ModelTextures = DicTexturesByModel[ArrayMaterialName];
            if (!ModelTextures.HasCanvases)
            {
                return null;
            }

            ModelTextures.Paint(ListStroke);
            return ModelTextures.DicTexture;
        }

        /// <summary>
        /// Gives back the pictures painted; they are made again if the character is still drawn.
        /// </summary>
        public void Release()
        {
            foreach (DungeonMonsterTextures ActiveTextures in DicTexturesByModel.Values)
            {
                ActiveTextures.Dispose();
            }

            DicTexturesByModel.Clear();
            DicPictureByName.Clear();
        }

        private MonsterTextureGroup GetGroup(int Number)
        {
            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                if (ActiveGroup.Number == Number)
                {
                    return ActiveGroup;
                }
            }

            MonsterTextureGroup NewGroup = new MonsterTextureGroup(Number);
            ListGroup.Add(NewGroup);
            return NewGroup;
        }

        private void LoadPictures(GraphicsDevice g)
        {
            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                foreach (MonsterTextureFrame ActiveFrame in ActiveGroup.ListFrame)
                {
                    LoadPicture(g, ActiveFrame.SourceName);
                    LoadPicture(g, ActiveFrame.DestinationName);
                }
            }
        }

        /// <summary>
        /// A picture of the last cfg that has it. One missing everywhere leaves its records out.
        /// </summary>
        private void LoadPicture(GraphicsDevice g, string PictureName)
        {
            if (DicPictureByName.ContainsKey(PictureName))
            {
                return;
            }

            foreach (DungeonEventModel ActiveDefinition in ListDefinition)
            {
                string PicturePath = BrightSkyContent.GetMapCharacterPicturePath(ActiveDefinition.PackPath, ActiveDefinition.ConfigName, PictureName);
                if (File.Exists(PicturePath))
                {
                    DicPictureByName.Add(PictureName, MonsterPicture.Load(g, PicturePath));
                    return;
                }
            }
        }
    }
}
