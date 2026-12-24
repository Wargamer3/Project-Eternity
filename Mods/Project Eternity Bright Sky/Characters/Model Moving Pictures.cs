using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The pictures of the characters that move by themselves outside of the events (the TEX_ANIME groups their packs turn on): the eyes of Max and
    /// Monica that blink, the ridepod's treads and jets, the fires and the skins of the monsters. As in the game, all the models of a pack share the
    /// pictures of its bank, and they only move on while one of them is drawn.
    /// </summary>
    public class ModelMovingPictures
    {
        /// <summary>
        /// The pictures of a bank and what each model that wears them is drawn with.
        /// </summary>
        private class PictureBank
        {
            public readonly GridMapTextures Textures;
            public readonly Dictionary<CharacterModel, Dictionary<int, Texture2D>> DicTextureByModel;
            public bool IsShown;
            public bool IsReady;

            public PictureBank(GridMapTextures Textures)
            {
                this.Textures = Textures;
                DicTextureByModel = new Dictionary<CharacterModel, Dictionary<int, Texture2D>>();
                IsShown = false;
                IsReady = false;
            }
        }

        private readonly GraphicsDevice Device;
        private readonly Dictionary<string, PictureBank> DicBankByPath;

        public ModelMovingPictures(GraphicsDevice Device)
        {
            this.Device = Device;
            DicBankByPath = new Dictionary<string, PictureBank>();
        }

        /// <summary>
        /// The textures to draw the model with, by material: DicBaseTexture (or none, null) under the pictures of PictureFolder that the groups of
        /// PackPath move. A bank shows them once Prepare or Step has drawn them.
        /// </summary>
        public Dictionary<int, Texture2D> GetMaterialTextures(CharacterModel Model, string PackPath, string PictureFolder, Dictionary<int, Texture2D> DicBaseTexture)
        {
            PictureBank Bank = AddBank(PackPath, PictureFolder);
            Bank.IsShown = true;
            if (!Bank.IsReady || !Bank.Textures.HasMovingPicture)
            {
                return DicBaseTexture;
            }

            Dictionary<int, Texture2D> DicTexture;
            if (!Bank.DicTextureByModel.TryGetValue(Model, out DicTexture))
            {
                DicTexture = Bank.Textures.GetMaterialTextures(Model);
                if (DicBaseTexture != null)
                {
                    foreach (KeyValuePair<int, Texture2D> ActiveTexture in DicBaseTexture)
                    {
                        if (!DicTexture.ContainsKey(ActiveTexture.Key))
                        {
                            DicTexture.Add(ActiveTexture.Key, ActiveTexture.Value);
                        }
                    }
                }

                Bank.DicTextureByModel.Add(Model, DicTexture);
            }

            return DicTexture;
        }

        /// <summary>
        /// The pictures of a pack read before one of its models is drawn.
        /// </summary>
        public void Load(string PackPath)
        {
            AddBank(PackPath, PackPath);
        }

        private PictureBank AddBank(string PackPath, string PictureFolder)
        {
            PictureBank Bank;
            if (!DicBankByPath.TryGetValue(PictureFolder, out Bank))
            {
                Bank = new PictureBank(new GridMapTextures(Device, PackPath, PictureFolder));
                DicBankByPath.Add(PictureFolder, Bank);
            }

            return Bank;
        }

        /// <summary>
        /// Draws the pictures of the banks read since the last frame, before the frame itself: the packs hold them unfinished.
        /// </summary>
        public void Prepare()
        {
            Viewport View = Device.Viewport;
            RenderTargetBinding[] ArrayBinding = null;
            foreach (PictureBank ActiveBank in DicBankByPath.Values)
            {
                if (ActiveBank.IsReady)
                {
                    continue;
                }

                ActiveBank.IsReady = true;
                if (ActiveBank.Textures.HasMovingPicture)
                {
                    if (ArrayBinding == null)
                    {
                        ArrayBinding = Device.GetRenderTargets();
                    }

                    ActiveBank.Textures.Step();
                }
            }

            if (ArrayBinding != null)
            {
                Device.SetRenderTargets(ArrayBinding);
                Device.Viewport = View;
            }
        }

        /// <summary>
        /// A tick of the pictures drawn since the last one.
        /// </summary>
        public void Step()
        {
            foreach (PictureBank ActiveBank in DicBankByPath.Values)
            {
                if (ActiveBank.IsShown)
                {
                    ActiveBank.IsShown = false;
                    ActiveBank.IsReady = true;
                    ActiveBank.Textures.Step();
                }
            }
        }

        public void Dispose()
        {
            foreach (PictureBank ActiveBank in DicBankByPath.Values)
            {
                ActiveBank.Textures.Dispose();
            }

            DicBankByPath.Clear();
        }
    }
}
