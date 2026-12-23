using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The second sets of pictures some bosses change to during the fight (_LOAD_RESERV_IMG, _TRANS_RESERV_IMG), each read once from the folder the
    /// import saved its bank in (dungeon/monster/b11a_g.img in Textures/dungeon/monster/b11a_g).
    /// </summary>
    public class MonsterSparePictures
    {
        private readonly GraphicsDevice Device;
        private readonly List<string> ListLoadError;
        private readonly Dictionary<string, Dictionary<string, Texture2D>> DicPictureByBank;

        public MonsterSparePictures(GraphicsDevice Device, List<string> ListLoadError)
        {
            this.Device = Device;
            this.ListLoadError = ListLoadError;
            DicPictureByBank = new Dictionary<string, Dictionary<string, Texture2D>>();
        }

        /// <summary>
        /// The bank's pictures by the materials of the model that wear them.
        /// </summary>
        public Dictionary<int, Texture2D> GetMaterialTextures(string BankPath, CharacterModel Model)
        {
            Dictionary<string, Texture2D> DicPicture;
            if (!DicPictureByBank.TryGetValue(BankPath, out DicPicture))
            {
                DicPicture = LoadBank(BankPath);
                DicPictureByBank.Add(BankPath, DicPicture);
            }

            Dictionary<int, Texture2D> DicTexture = new Dictionary<int, Texture2D>();
            foreach (KeyValuePair<string, Texture2D> ActivePicture in DicPicture)
            {
                foreach (int ActiveMaterial in Model.GetPictureMaterials(ActivePicture.Key))
                {
                    DicTexture[ActiveMaterial] = ActivePicture.Value;
                }
            }

            return DicTexture;
        }

        private Dictionary<string, Texture2D> LoadBank(string BankPath)
        {
            Dictionary<string, Texture2D> DicPicture = new Dictionary<string, Texture2D>();
            string FolderPath = BrightSky2Content.TexturesPath + BrightSky2Content.GetPictureBankFolder(BankPath);
            if (!Directory.Exists(FolderPath))
            {
                ListLoadError.Add("Missing " + FolderPath);
                return DicPicture;
            }

            foreach (string PicturePath in Directory.GetFiles(FolderPath, "*" + BrightSky2Content.PictureExtension))
            {
                DicPicture.Add(Path.GetFileNameWithoutExtension(PicturePath), BrightSky2Interface.LoadSheet(Device, PicturePath, ListLoadError));
            }

            return DicPicture;
        }
    }
}
