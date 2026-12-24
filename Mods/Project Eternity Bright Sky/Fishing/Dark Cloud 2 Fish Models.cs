using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The models of the aquarium's fish, each with the picture of its colour, and of what is around them, loaded when they are first drawn.
    /// </summary>
    public class DarkCloud2FishModels
    {
        private readonly GraphicsDevice Device;
        private readonly ContentManager Content;
        private readonly List<string> ListLoadError;
        private readonly Dictionary<string, CharacterModel> DicModelByPath;
        private readonly Dictionary<int, Texture2D> DicFishPicture;

        public DarkCloud2FishModels(GraphicsDevice Device, ContentManager Content, List<string> ListLoadError)
        {
            this.Device = Device;
            this.Content = Content;
            this.ListLoadError = ListLoadError;
            DicModelByPath = new Dictionary<string, CharacterModel>();
            DicFishPicture = new Dictionary<int, Texture2D>();
        }

        public Texture2D LoadPicture(string Folder, string PictureName)
        {
            return BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(Folder, PictureName), ListLoadError);
        }

        public CharacterModel GetModel(string ModelPath)
        {
            CharacterModel FoundModel;
            if (!DicModelByPath.TryGetValue(ModelPath, out FoundModel))
            {
                FoundModel = null;
                string FilePath = BrightSky2Content.ModelsPath + ModelPath + BrightSky2Content.ModelExtension;
                if (File.Exists(FilePath))
                {
                    FoundModel = new CharacterModel(Device, Content, FilePath);
                }
                else
                {
                    ListLoadError.Add("Missing " + FilePath);
                }

                DicModelByPath.Add(ModelPath, FoundModel);
            }

            return FoundModel;
        }

        /// <summary>
        /// The model of a fish's kind in the fish's colour, or null.
        /// </summary>
        public CharacterModel GetFishModel(PartyBagSlot Slot)
        {
            bool IsElectric = Slot.Fish.HasFlag(DarkCloud2Fish.FlagElectric);
            CharacterModel FishModel = GetModel(DarkCloud2AquariumContent.GetFishModelPath(DarkCloud2FishTable.GetKindOfItem(Slot.ItemNumber).FileName, IsElectric));
            if (FishModel == null)
            {
                return null;
            }

            if (IsElectric)
            {
                FishModel.SetMaterialTextures(null);
            }
            else
            {
                FishModel.SetMaterialTextures(GetFishTextures(FishModel, Slot.Fish.Color));
            }

            return FishModel;
        }

        /// <summary>
        /// FishIMGReplace: the picture of the fish's colour on every material.
        /// </summary>
        private Dictionary<int, Texture2D> GetFishTextures(CharacterModel FishModel, int FishColor)
        {
            Texture2D ColorPicture;
            if (!DicFishPicture.TryGetValue(FishColor, out ColorPicture))
            {
                ColorPicture = LoadPicture(DarkCloud2AquariumContent.FishFolder, DarkCloud2AquariumContent.GetFishColorPicture(FishColor));
                DicFishPicture.Add(FishColor, ColorPicture);
            }

            if (ColorPicture == null)
            {
                return null;
            }

            Dictionary<int, Texture2D> DicTexture = new Dictionary<int, Texture2D>();
            foreach (int ActiveMaterial in FishModel.GetPictureMaterials(DarkCloud2AquariumContent.FishPicture))
            {
                DicTexture.Add(ActiveMaterial, ColorPicture);
            }

            return DicTexture;
        }

        public void Dispose()
        {
            foreach (KeyValuePair<string, CharacterModel> ActiveModel in DicModelByPath)
            {
                if (ActiveModel.Value != null)
                {
                    ActiveModel.Value.Dispose();
                }
            }

            foreach (KeyValuePair<int, Texture2D> ActivePicture in DicFishPicture)
            {
                if (ActivePicture.Value != null)
                {
                    ActivePicture.Value.Dispose();
                }
            }
        }
    }
}
