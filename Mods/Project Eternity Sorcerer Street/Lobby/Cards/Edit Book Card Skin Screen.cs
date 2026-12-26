using ProjectEternity.Core.Rendering;
using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;
using Microsoft.Xna.Framework.Content.Builder;
using System.Threading;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class EditBookCardSkinScreen : GameScreen
    {
        private const int CardCenterX = 1650;
        private const int CardWidth = 652;
        private const int CardHeight = 816;
        private const int ModelX = 2220;
        private const int SkinNameX = 1900;
        private const int SkinNameY = 1708;

        #region Ressources

        private SpriteFont fntMenuText;
        private SpriteFont fntMenuTextBigger;
        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;

        private CardSymbols Symbols;

        #endregion

        private readonly Player ActivePlayer;
        private readonly LobbyKeyboard NameKeyboard;
        private readonly VisibleCardIllustrations CardIllustrations;
        private CardInfo ActiveCard;
        private SorcererStreetUnit PreviewCreaturePiece;
        private LobbyMenuList MenuList;
        private bool IsChangingName;

        public EditBookCardSkinScreen(Player ActivePlayer, CardInfo ActiveCard)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.ActivePlayer = ActivePlayer;
            NameKeyboard = new LobbyKeyboard("Change Name", "Enter a new name");
            CardIllustrations = new VisibleCardIllustrations(Content);
            InitCard(ActiveCard);
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntMenuTextBigger = Content.Load<SpriteFont>("Fonts/Arial30");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            Symbols = CardSymbols.Symbols;

            MenuList = new LobbyMenuList(Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top"), fntOxanimumRegular);
            MenuList.ListRow.Add("Create New Skin");
            MenuList.ListRow.Add("Change Name");
            MenuList.ListRow.Add("Change Card Image");
            MenuList.ListRow.Add("Change 3D Model");
            MenuList.ListRow.Add("Return");
        }

        public override void Unload()
        {
            ReleasePreviewCreature();
        }

        private void InitCard(CardInfo ActiveCard)
        {
            this.ActiveCard = ActiveCard;
            CardIllustrations.LoadIllustration(ActiveCard.Card);

            if (ActiveCard.Card is CreatureCard)
            {
                ShowCreature((CreatureCard)ActiveCard.Card);
            }
        }

        private void ShowCreature(CreatureCard Card)
        {
            PreviewCreaturePiece = new SorcererStreetUnit();
            PreviewCreaturePiece.SetCreatureBoardModel(SorcererStreetGltf.LoadBoardModel(Content, Card.GetModelFilePath()));
        }

        private void ReleasePreviewCreature()
        {
            if (PreviewCreaturePiece != null)
            {
                PreviewCreaturePiece.UnitGltfModel.Dispose();
                PreviewCreaturePiece = null;
            }
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);
            if (PreviewCreaturePiece != null && PreviewCreaturePiece.BoardAnimation != null)
            {
                PreviewCreaturePiece.BoardAnimation.Update(gameTime);
            }

            if (IsChangingName)
            {
                UpdateName();
                return;
            }

            MenuList.Update(gameTime);

            if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                OpenActiveRow();
            }
            else if (InputHelper.InputRightPressed() && ActiveCard.HasSkins())
            {
                ActiveCard.ChangeSkin(1);
                ReleasePreviewCreature();
                ShowCreature((CreatureCard)ActiveCard.CardSkin);
            }
            else if (InputHelper.InputLeftPressed() && ActiveCard.HasSkins())
            {
                ActiveCard.ChangeSkin(-1);
                ReleasePreviewCreature();
                ShowCreature((CreatureCard)ActiveCard.CardSkin);
            }
        }

        private void UpdateName()
        {
            NameKeyboard.Update();
            if (!NameKeyboard.IsClosed())
            {
                return;
            }

            IsChangingName = false;
            if (!NameKeyboard.WasCancelled())
            {
                ActiveCard.CardSkin.Name = NameKeyboard.GetText();
            }
        }

        private void OpenActiveRow()
        {
            switch (MenuList.CursorIndex)
            {
                case 0:
                    CreateNewSkin();
                    break;

                case 1:
                    if (ActiveCard.SelectedSkinIndex >= 0)
                    {
                        NameKeyboard.Open(ActiveCard.CardSkin.Name);
                        IsChangingName = true;
                    }
                    break;

                case 2:
                    Thread ChangeTextureThread = new Thread(ChangeTexture);
                    ChangeTextureThread.SetApartmentState(ApartmentState.STA);
                    ChangeTextureThread.Start();
                    ChangeTextureThread.Join();
                    break;

                case 3:
                    Thread ChangeModelThread = new Thread(ChangeModel);
                    ChangeModelThread.SetApartmentState(ApartmentState.STA);
                    ChangeModelThread.Start();
                    ChangeModelThread.Join();
                    break;

                case 4:
                    RemoveScreen(this);
                    break;
            }
        }

        private void CreateNewSkin()
        {
            Card NewSkinCard = ActiveCard.Card.Copy(PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
            ActiveCard.ListOwnedCardSkin.Add(new CardSkinInfo(ActiveCard.Card.Name, ActiveCard.Card.Name, ActiveCard.Card.Name, NewSkinCard, true));
            ActiveCard.SelectedSkinIndex = ActiveCard.ListOwnedCardSkin.Count - 1;
            ActiveCard.CardSkin = NewSkinCard;
        }

        private void ChangeTexture()
        {
            if (ActiveCard.SelectedSkinIndex < 0)
            {
                return;
            }

            OpenFileDialog SpriteFileDialog = new OpenFileDialog()
            {
                FileName = "Select a sprite to import",
                Filter = "Sprite files (*.png)|*.png",
                Title = "Open sprite file"
            };
            if (SpriteFileDialog.ShowDialog() == DialogResult.OK)
            {
                string filePath = SpriteFileDialog.FileName;
                string fileName = SpriteFileDialog.SafeFileName;
                fileName = fileName.Substring(0, fileName.Length - 4);
                ContentBuilder Builder = new ContentBuilder();
                Builder.Add(filePath, fileName, "TextureImporter", "TextureProcessor");
                string buildError = Builder.Build();
                string NewSpriteFileName = ActiveCard.Card.Name + ActiveCard.SelectedSkinIndex;
                string NewSpriteRootFolder = "Content/Sorcerer Street/Creature Cards";
                string NewSpriteFileFolder = Path.GetDirectoryName(ActiveCard.Card.Path.Substring(0, ActiveCard.Card.Path.Length - ActiveCard.Card.Name.Length));
                Builder.CopyBuildOutput(fileName, NewSpriteFileName, NewSpriteRootFolder + "\\" + NewSpriteFileFolder);
                ActiveCard.CardSkin.sprCard = Content.Load<Texture2D>("Sorcerer Street/Creature Cards/" + NewSpriteFileFolder + " \\" + NewSpriteFileName);
            }
        }

        private void ChangeModel()
        {
            if (ActiveCard.SelectedSkinIndex < 0)
            {
                return;
            }

            OpenFileDialog ModelFileDialog = new OpenFileDialog()
            {
                FileName = "Select a model to import",
                Filter = "Board models (*.glb)|*.glb",
                Title = "Open model file"
            };
            if (ModelFileDialog.ShowDialog() == DialogResult.OK)
            {
                CreatureCard SkinCard = (CreatureCard)ActiveCard.CardSkin;
                string SkinName = ActiveCard.Card.Name + ActiveCard.SelectedSkinIndex;
                string CardFolder = Path.GetDirectoryName(ActiveCard.Card.Path.Substring(0, ActiveCard.Card.Path.Length - ActiveCard.Card.Name.Length)).Replace('\\', '/');
                SkinCard.ModelPath = "Sorcerer Street/Models/Creatures/" + CardFolder + "/" + SkinName + "/" + SkinName;
                string SkinModelFile = Path.Combine("Content", SkinCard.ModelPath + ".glb");
                Directory.CreateDirectory(Path.GetDirectoryName(SkinModelFile));
                File.Copy(ModelFileDialog.FileName, SkinModelFile, true);
                SkinCard.GamePiece.SetCreatureBoardModel(null);
                SkinCard.GamePiece.GltfPath = ContentPaths.GetReadPath(SkinModelFile);
                ReleasePreviewCreature();
                ShowCreature(SkinCard);
            }
        }

        private string GetHelpText()
        {
            switch (MenuList.CursorIndex)
            {
                case 0:
                    return "Create a skin from this creature";

                case 4:
                    return "Return to the card";
            }

            if (ActiveCard.SelectedSkinIndex < 0)
            {
                return "Create or choose a skin first";
            }

            return "Left/Right Change Skin";
        }

        private string GetSkinText()
        {
            if (ActiveCard.SelectedSkinIndex < 0)
            {
                return "Current Skin: Default";
            }

            return "Current Skin " + (ActiveCard.SelectedSkinIndex + 1) + ": " + ActiveCard.CardSkin.Name;
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            SorcererStreetInventoryScreen.CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            SorcererStreetInventoryScreen.CubeBackground.Draw(g, true);

            g.DrawString(fntOxanimumBoldTitle, "CARD SKINS", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            MenuList.Draw(g);

            Rectangle CardRectangle = new Rectangle((int)((CardCenterX - CardWidth / 2) * Ratio), Constants.Height / 2 - (int)(CardHeight * Ratio / 2), (int)(CardWidth * Ratio), (int)(CardHeight * Ratio));
            g.Draw(CardIllustrations.GetIllustration(ActiveCard.CardSkin), CardRectangle, Color.White);
            SorcererStreetInventoryScreen.DrawCardInformation(g, Symbols, fntMenuTextBigger, ActivePlayer, ActiveCard.CardSkin);

            g.DrawStringCentered(fntOxanimumRegular, GetSkinText(), new Vector2((int)(SkinNameX * Ratio), (int)(SkinNameY * Ratio)), ColorText);
            g.DrawString(fntOxanimumRegular, GetHelpText(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Confirm", "Return", ColorText);

            g.End();
            g.Begin();

            GraphicsDevice.SamplerStates[0] = SamplerState.PointWrap;
            GameScreen.GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            GameScreen.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GameScreen.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.White, 1f, 0);

            if (PreviewCreaturePiece != null && PreviewCreaturePiece.UnitGltfModel != null)
            {
                GameScreen.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
                Matrix PreviewView = SorcererStreetGltf.Portrait(4f * Ratio, ModelX * Ratio, 1360f * Ratio);
                PreviewCreaturePiece.DrawBoardModel(PreviewView, SorcererStreetGltf.PortraitProjection(-1200f * Ratio, 1400f * Ratio), Matrix.Identity, false);
            }
        }
    }
}
