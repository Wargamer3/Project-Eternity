using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.UI;
using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CharacterSelectionScreen : GameScreen
    {
        #region Ressources

        private FMODSound sndButtonOver;
        private FMODSound sndButtonClick;

        private CardSymbols Symbols;

        private Texture2D sprSelectAUnitToBuy;

        private SpriteFont fntOxanimumBold;
        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntMenuText;

        private TextButton ReturnToLobbyButton;
        private DropDownButton PlayerControlDropDown;

        private CubeBackgroundSmall CubeBackground;

        private IUIElement[] ArrayUIElement;

        #endregion

        private int CharacterMenuX = 70;
        private int CharacterMenuY = 150;
        private int BoxWidth = 160;
        private int BoxHeight = 140;
        private int SpriteBoxWidth = 148;
        private int LineHeight = 155;
        private int BoxPerLine;

        private const int CharacterModelBoxWidth = 450;
        private int RightSectionCenterX = 1500;
        private int SkinSpriteWidth = 75;
        private int SkinSpriteHeight = 64;
        private int SkinBoxWidth = 90;
        private int SkinBoxHeight = 74;
        private int SkinSectionY = 800;

        private Player ActivePlayer;
        private readonly bool CanChangePlayer;

        private const int ScrollbarWidth = 25;
        private const int RowsPerWheelNotch = 1;
        private const int NoPortrait = -1;
        private const double ModelLoadDelay = 0.25;
        private int FirstPortraitRow;
        private int VisiblePortraitRows;
        private int CursorPortraitIndex;
        private Scrollbar PortraitScrollbar;
        private Rectangle PortraitArea;

        private PlayerCharacterInfo PreviewCharacter;
        private double PreviewSeconds;

        private CharacterInventoryContainer CurrentContainer;
        private List<CharacterInventoryContainer> ListLastContainer;

        public CharacterSelectionScreen(CardSymbols Symbols, Player ActivePlayer, bool CanChangePlayer)
        {
            this.Symbols = Symbols;
            this.CanChangePlayer = CanChangePlayer;

            ListLastContainer = new List<CharacterInventoryContainer>();
            SetPlayer(ActivePlayer);

            CubeBackground = new CubeBackgroundSmall();
        }

        public override void Load()
        {
            sndButtonOver = new FMODSound(FMODSystem, "Content/Triple Thunder/Menus/SFX/Button Over.wav");
            sndButtonClick = new FMODSound(FMODSystem, "Content/Triple Thunder/Menus/SFX/Button Click.wav");
            float Ratio = Constants.Height / 2160f;
            CharacterMenuX = (int)(70 * Ratio);
            int PortraitSectionRight = Math.Min(Constants.Width - Constants.Width / 3, RightSectionCenterX - CharacterModelBoxWidth / 2);
            BoxPerLine = Math.Max(1, (PortraitSectionRight - CharacterMenuX - ScrollbarWidth - 6) / BoxWidth);
            VisiblePortraitRows = Math.Max(1, (Constants.Height - CharacterMenuY - 15) / LineHeight);
            PortraitArea = new Rectangle(CharacterMenuX, CharacterMenuY, BoxPerLine * BoxWidth, (VisiblePortraitRows - 1) * LineHeight + BoxHeight);
            PortraitScrollbar = new Scrollbar(MenuHelper.sprScrollbarBackground, MenuHelper.sprScrollbar, new Vector2(PortraitArea.Right + 4, PortraitArea.Y), Ratio, PortraitArea.Height, 0,
                OnPortraitScrollbarChange);
            ShowPlayerCharacters();
            CursorPortraitIndex = GetCharacterUnderMouse(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y);
            int DrawX = (int)(Constants.Width - 502 * Ratio);
            int DrawY = (int)(100 * Ratio);
            ReturnToLobbyButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Big}{Centered}{Color:65,70,65,255}Return To Lobby}}", "Deathmatch/Lobby Menu/Interactive/Button Back To Lobby", new Vector2(DrawX, DrawY), 4, 1, Ratio, OnButtonOver, SelectBackToLobbyButton);
            string[] ArrayPlayerName = new string[PlayerManager.ListLocalPlayer.Count];
            for (int P = 0; P < PlayerManager.ListLocalPlayer.Count; P++)
            {
                ArrayPlayerName[P] = "{{Text:{Font:Oxanium Light Bigger}{Centered}{Color:243, 243, 243, 255}" + PlayerManager.ListLocalPlayer[P].Name + "}}";
            }

            if (CanChangePlayer)
            {
                PlayerControlDropDown = new DropDownButton(Content, "{{Text:{Font:Oxanium Light Bigger}{Centered}{Color:243, 243, 243, 255}" + ActivePlayer.Name + "}}", ArrayPlayerName, "Deathmatch/Lobby Menu/Interactive/Button Grey", new Vector2((int)(2400 * Ratio), (int)(120 * Ratio)), 4,
                    1, Ratio, OnButtonOver, (SelectedIndex, SelectedItem) =>
                {
                    OnPlayerControlChange(SelectedIndex, SelectedItem);
                });
                ArrayUIElement = new IUIElement[]
                {
                    PlayerControlDropDown,
                    ReturnToLobbyButton,
                };
            }
            else
            {
                ArrayUIElement = new IUIElement[]
                {
                    ReturnToLobbyButton,
                };
            }

            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
            fntOxanimumBold = Content.Load<SpriteFont>("Fonts/Oxanium Bold");
            fntOxanimumBoldTitle = Content.Load<SpriteFont>("Fonts/Oxanium Bold Title");
            sprSelectAUnitToBuy = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Frame Outline");
            CubeBackground.Load(Content);
        }

        public override void Unload()
        {
            SoundSystem.ReleaseSound(sndButtonOver);
            SoundSystem.ReleaseSound(sndButtonClick);
            CubeBackground.Unload();
        }

        public override void Update(GameTime gameTime)
        {
            foreach (IUIElement ActiveButton in ArrayUIElement)
            {
                ActiveButton.Update(gameTime);
            }

            int PreviousFirstPortraitRow = FirstPortraitRow;
            PortraitScrollbar.Update(gameTime);
            PortraitScrollbar.UpdateMouseWheel(PortraitArea, RowsPerWheelNotch);
            if (MouseHelper.MouseMoved() || FirstPortraitRow != PreviousFirstPortraitRow)
            {
                CursorPortraitIndex = GetCharacterUnderMouse(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y);
            }

            UpdateCursorNavigation();
            UpdateCharacterSelection();
            UpdateCharacterSkinSelection();
            UpdatePreviewCharacter(gameTime);
            foreach (PlayerCharacterSkin OwnedSkin in PreviewCharacter.ListOwnedUnitSkin)
            {
                if (OwnedSkin.CharacterSkin == null)
                {
                    OwnedSkin.CharacterSkin = new PlayerCharacter(OwnedSkin.SkinRelativePath, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                }
            }

            if (PreviewCharacter.Character.GLTFModel != null)
            {
                PreviewCharacter.Character.GLTFModel.PlayAnimation(0);
                PreviewCharacter.Character.GLTFModel.Update(gameTime);
            }

            if (InputHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Microsoft.Xna.Framework.Input.Keys.Escape))
            {
                RemoveScreen(this);
            }
        }

        private void SetPlayer(Player ActivePlayer)
        {
            this.ActivePlayer = ActivePlayer;
            CurrentContainer = ActivePlayer.Inventory.RootCharacterContainer;
            ListLastContainer.Clear();
        }

        private void ShowPlayerCharacters()
        {
            ShowContainer(ActivePlayer.Inventory.RootCharacterContainer);

            int CharacterIndex = CurrentContainer.ListCharacter.IndexOf(ActivePlayer.Inventory.Character);
            if (CharacterIndex >= 0)
            {
                ShowPortraitRow((GetFirstCharacterIndex() + CharacterIndex) / BoxPerLine);
            }
        }

        private void ShowContainer(CharacterInventoryContainer NewContainer)
        {
            CurrentContainer = NewContainer;
            FirstPortraitRow = 0;
            PortraitScrollbar.ChangeMaxValue((GetPortraitCount() + BoxPerLine - 1) / BoxPerLine - VisiblePortraitRows);
            PortraitScrollbar.SetValue(FirstPortraitRow);
            CursorPortraitIndex = GetCharacterUnderMouse(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y);
        }

        private void ShowPortraitRow(int PortraitRow)
        {
            if (PortraitRow < FirstPortraitRow)
            {
                FirstPortraitRow = PortraitRow;
            }
            else if (PortraitRow >= FirstPortraitRow + VisiblePortraitRows)
            {
                FirstPortraitRow = PortraitRow - VisiblePortraitRows + 1;
            }

            PortraitScrollbar.SetValue(FirstPortraitRow);
        }

        private void OnPortraitScrollbarChange(float ScrollbarValue)
        {
            FirstPortraitRow = (int)Math.Round(ScrollbarValue);
        }

        private int GetPortraitCount()
        {
            return GetFirstCharacterIndex() + CurrentContainer.ListCharacter.Count;
        }

        private int GetFirstCharacterIndex()
        {
            int FirstCharacterIndex = CurrentContainer.ListFolder.Count;
            if (ListLastContainer.Count > 0)
            {
                ++FirstCharacterIndex;
            }
            return FirstCharacterIndex;
        }

        private void UpdateCursorNavigation()
        {
            int CursorOffset = 0;
            if (InputHelper.InputLeftPressed())
            {
                CursorOffset = -1;
            }
            else if (InputHelper.InputRightPressed())
            {
                CursorOffset = 1;
            }
            else if (InputHelper.InputUpPressed())
            {
                CursorOffset = -BoxPerLine;
            }
            else if (InputHelper.InputDownPressed())
            {
                CursorOffset = BoxPerLine;
            }

            if (CursorOffset == 0)
            {
                return;
            }

            if (CursorPortraitIndex == NoPortrait)
            {
                int CharacterIndex = CurrentContainer.ListCharacter.IndexOf(ActivePlayer.Inventory.Character);
                CursorPortraitIndex = GetFirstCharacterIndex() + Math.Max(0, CharacterIndex);
            }
            else
            {
                CursorPortraitIndex = Math.Max(0, CursorPortraitIndex + CursorOffset);
            }

            CursorPortraitIndex = Math.Min(CursorPortraitIndex, GetPortraitCount() - 1);
            ShowPortraitRow(CursorPortraitIndex / BoxPerLine);
        }

        private void UpdatePreviewCharacter(GameTime gameTime)
        {
            PlayerCharacterInfo NewPreviewCharacter = ActivePlayer.Inventory.Character;
            if (CursorPortraitIndex >= GetFirstCharacterIndex())
            {
                NewPreviewCharacter = CurrentContainer.ListCharacter[CursorPortraitIndex - GetFirstCharacterIndex()];
            }

            PreviewSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (NewPreviewCharacter != PreviewCharacter)
            {
                PreviewCharacter = NewPreviewCharacter;
                PreviewSeconds = 0;
            }

            if (PreviewCharacter == ActivePlayer.Inventory.Character || PreviewSeconds >= ModelLoadDelay)
            {
                PreviewCharacter.Character.LoadCharacterModel(Content);
            }
        }

        private void SaveSelection()
        {
            if (PlayerManager.ListLocalPlayer.Contains(ActivePlayer))
            {
                ActivePlayer.SaveLocally();
            }
        }

        private void OnButtonOver()
        {
            sndButtonOver.Play();
        }

        private void SelectBackToLobbyButton()
        {
            sndButtonClick.Play();
            RemoveScreen(this);
        }

        private void OnPlayerControlChange(int SelectedIndex, string _)
        {
            sndButtonClick.Play();
            if (SelectedIndex >= 0)
            {
                SetPlayer((Player)PlayerManager.ListLocalPlayer[SelectedIndex]);
                ShowPlayerCharacters();
            }
        }

        private void UpdateCharacterSelection()
        {
            if (CursorPortraitIndex == NoPortrait || !InputHelper.InputConfirmPressed())
            {
                return;
            }

            int FolderIndex = CursorPortraitIndex;
            if (ListLastContainer.Count > 0)
            {
                --FolderIndex;
            }

            if (FolderIndex < 0)
            {
                CharacterInventoryContainer LastContainer = ListLastContainer[ListLastContainer.Count - 1];
                ListLastContainer.RemoveAt(ListLastContainer.Count - 1);
                ShowContainer(LastContainer);
            }
            else if (FolderIndex < CurrentContainer.ListFolder.Count)
            {
                ListLastContainer.Add(CurrentContainer);
                ShowContainer(CurrentContainer.ListFolder[FolderIndex]);
            }
            else
            {
                ActivePlayer.Inventory.Character = CurrentContainer.ListCharacter[FolderIndex - CurrentContainer.ListFolder.Count];
                SaveSelection();
            }
        }

        private void UpdateCharacterSkinSelection()
        {
            if (MouseHelper.InputLeftButtonPressed())
            {
                int SelectedSkinIndex = GetCharacterSkinUnderMouse(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y);

                if (SelectedSkinIndex < 0)
                {
                    return;
                }

                ActivePlayer.Inventory.ActiveSkinIndex = (byte)SelectedSkinIndex;
                SaveSelection();
            }
        }

        private int GetCharacterUnderMouse(int MouseX, int MouseY)
        {
            if (!PortraitArea.Contains(MouseX, MouseY))
            {
                return NoPortrait;
            }

            int PortraitX = MouseX - CharacterMenuX;
            int PortraitY = MouseY - CharacterMenuY;
            int SpriteOffset = (BoxWidth - SpriteBoxWidth) / 2;
            int ColumnX = PortraitX % BoxWidth;
            int RowY = PortraitY % LineHeight;
            int PortraitIndex = (FirstPortraitRow + PortraitY / LineHeight) * BoxPerLine + PortraitX / BoxWidth;
            if (ColumnX < SpriteOffset || RowY < 4 || RowY >= BoxHeight || PortraitIndex >= GetPortraitCount())
            {
                return NoPortrait;
            }

            return PortraitIndex;
        }

        private int GetCharacterSkinUnderMouse(int MouseX, int MouseY)
        {
            int X = RightSectionCenterX;
            int DrawY = SkinSectionY;
            int SpriteOffset = 5;

            int BoxPerLine = 5;

            int SkinCount = ActivePlayer.Inventory.Character.ListOwnedUnitSkin.Count;
            int TotalSkinSize = SkinCount * (SkinBoxWidth + 5);

            X -= (TotalSkinSize - SkinBoxWidth - 5 + SkinBoxWidth) / 2;

            int MouseIndex = (MouseX - X) / SkinBoxWidth + ((MouseY - DrawY) / LineHeight) * BoxPerLine;
            int MouseXFinal = (MouseX - X) % SkinBoxWidth;
            int MouseYFinal = (MouseY - DrawY) % LineHeight;

            if (MouseIndex >= 0 && MouseIndex < SkinCount && MouseXFinal >= SpriteOffset && MouseXFinal < SpriteOffset + SkinBoxWidth && MouseX >= X && MouseX < X + BoxPerLine * SkinBoxWidth
                && MouseYFinal >= 4 && MouseYFinal < 4 + SkinBoxHeight)
            {
                return MouseIndex;
            }

            return -1;
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            CubeBackground.Draw(g, true);

            int X = CharacterMenuX;
            int Y = Constants.Height / 20;

            Color TextColor = Color.FromNonPremultiplied(65, 70, 65, 255);
            float Ratio = Constants.Height / 2160f;
            g.DrawString(fntOxanimumBoldTitle, "CHARACTER", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), TextColor);
            g.DrawStringMiddleAligned(fntMenuText, ActivePlayer.Name, new Vector2(Constants.Width / 2, Y), Color.White);

            Y = CharacterMenuY;

            int FirstPortrait = FirstPortraitRow * BoxPerLine;
            int FirstCharacter = GetFirstCharacterIndex();
            int PortraitEnd = Math.Min(GetPortraitCount(), FirstPortrait + VisiblePortraitRows * BoxPerLine);
            PlayerCharacterInfo CharacterToDraw = ActivePlayer.Inventory.Character;

            for (int P = FirstPortrait; P < PortraitEnd; ++P)
            {
                int FinalX = X + P % BoxPerLine * BoxWidth;
                int FinalY = Y + (P / BoxPerLine - FirstPortraitRow) * LineHeight;
                DrawEmptyBox(g, new Vector2(FinalX, FinalY), BoxWidth, BoxHeight);

                if (P < FirstCharacter)
                {
                    string FolderName = "Last Folder";
                    int FolderIndex = P;
                    if (ListLastContainer.Count > 0)
                    {
                        --FolderIndex;
                    }
                    if (FolderIndex >= 0)
                    {
                        FolderName = CurrentContainer.ListFolder[FolderIndex].Name;
                    }
                    Rectangle FolderBox = new Rectangle(FinalX + 8, FinalY + 12, BoxWidth - 16, BoxHeight - 24);
                    DrawBox(g, new Vector2(FolderBox.X, FolderBox.Y), FolderBox.Width, FolderBox.Height, Color.Transparent);
                    g.Draw(sprPixel, FolderBox, Lobby.BackgroundColor);
                    g.DrawStringCenteredBackground(fntMenuText, FolderName, new Vector2(FinalX + BoxWidth / 2, FinalY + BoxHeight / 2), Color.White, sprPixel, Lobby.BackgroundColor);
                    if (P == CursorPortraitIndex)
                    {
                        g.Draw(sprPixel, FolderBox, Color.FromNonPremultiplied(255, 255, 255, 127));
                    }
                    continue;
                }

                PlayerCharacterInfo PortraitCharacter = CurrentContainer.ListCharacter[P - FirstCharacter];
                g.Draw(PortraitCharacter.Character.SpriteShop, new Vector2(FinalX + (BoxWidth - SpriteBoxWidth) / 2 + 3, FinalY + 7), Color.White);
                if (PortraitCharacter == ActivePlayer.Inventory.Character)
                {
                    MenuHelper.DrawFingerIcon(g, new Vector2(FinalX - 100 * Ratio, FinalY + 160 * Ratio));
                }
                if (P == CursorPortraitIndex)
                {
                    CharacterToDraw = PortraitCharacter;
                    g.Draw(sprPixel, new Rectangle(FinalX, FinalY, BoxWidth, BoxHeight), Color.FromNonPremultiplied(255, 255, 255, 127));
                }
            }

            if (CursorPortraitIndex >= FirstCharacter)
            {
                int HoverX = X + CursorPortraitIndex % BoxPerLine * BoxWidth;
                int HoverY = Y + (CursorPortraitIndex / BoxPerLine - FirstPortraitRow) * LineHeight + BoxHeight;
                DrawBox(g, new Vector2(HoverX - 10, HoverY), BoxWidth + 30, 25, Color.Black);
                g.DrawStringMiddleAligned(fntMenuText, CharacterToDraw.Character.Name, new Vector2(HoverX + 5 + BoxWidth / 2, HoverY), Color.White);
            }

            PortraitScrollbar.Draw(g);

            //Right Side

            X = RightSectionCenterX;
            g.Draw(GameScreen.sprPixel, new Rectangle(X - CharacterModelBoxWidth / 2, 200, CharacterModelBoxWidth, 550), Color.FromNonPremultiplied(Lobby.BackgroundColor.R, Lobby.BackgroundColor.G, Lobby.BackgroundColor.B, 50));
            DrawEmptyBox(g, new Vector2(X - CharacterModelBoxWidth / 2, 200), CharacterModelBoxWidth, 550);

            g.DrawStringCentered(fntMenuText, "Select a skin", new Vector2(X, Y), Color.White);

            int SkinCount = CharacterToDraw.ListOwnedUnitSkin.Count;
            int TotalSkinSize = SkinCount * (SkinBoxWidth + 5);

            X -= (TotalSkinSize - SkinBoxWidth - 5) / 2;
            for (int S = 0; S < SkinCount; ++S)
            {
                DrawEmptyBox(g, new Vector2(X - SkinBoxWidth / 2 - 2, SkinSectionY), SkinBoxWidth, SkinBoxHeight);
                g.Draw(CharacterToDraw.ListOwnedUnitSkin[S].CharacterSkin.SpriteShop, new Rectangle(X, SkinSectionY + 37, SkinSpriteWidth, SkinSpriteHeight), null, Color.White, 0, new Vector2(CharacterToDraw.ListOwnedUnitSkin[S].CharacterSkin.SpriteShop.Width / 2,
                    CharacterToDraw.ListOwnedUnitSkin[S].CharacterSkin.SpriteShop.Height / 2), SpriteEffects.None, 0);

                X += SkinBoxWidth;
            }

            X = RightSectionCenterX;
            X -= (TotalSkinSize - SkinBoxWidth - 5 + SkinBoxWidth) / 2;

            string SkinToDrawName = CharacterToDraw.Character.Name;

            int SelectedSkinIndex = GetCharacterSkinUnderMouse(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y);
            if (SelectedSkinIndex >= 0)
            {
                SkinToDrawName = CharacterToDraw.ListOwnedUnitSkin[SelectedSkinIndex].CharacterSkin.Name;
                int FinalX = X + ((MouseHelper.MouseStateCurrent.X - X) / SkinBoxWidth) * SkinBoxWidth;
                int FinalY = SkinSectionY + ((MouseHelper.MouseStateCurrent.Y - SkinSectionY) / LineHeight) * LineHeight;

                g.Draw(sprPixel, new Rectangle(FinalX + 5, FinalY + 5, SkinBoxWidth - 10, SkinBoxHeight - 10), Color.FromNonPremultiplied(255, 255, 255, 127));
            }

            g.Draw(sprSelectAUnitToBuy, new Vector2(2550 * Ratio, 780), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
            g.DrawStringCentered(fntOxanimumBold, SkinToDrawName, new Vector2((2550 + sprSelectAUnitToBuy.Width / 2) * Ratio, 1640 * Ratio), TextColor);

            foreach (IUIElement ActiveButton in ArrayUIElement)
            {
                ActiveButton.Draw(g);
            }

            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Select", "Return", TextColor);

            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Constants.Width, Constants.Height, 0, 300, -300);
            if (g.GraphicsDevice.UseHalfPixelOffset)
            {
                Projection = Matrix.CreateTranslation(-0.5f, -0.5f, 0) * Projection;
            }

            g.End();
            g.Begin();

            if (CharacterToDraw.Character.GLTFModel != null)
            {
                g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
                g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
                Matrix ModelProjection = Matrix.CreateOrthographicOffCenter(0, Constants.Width, Constants.Height, 0, -300, 300);
                if (g.GraphicsDevice.UseHalfPixelOffset)
                {
                    ModelProjection = Matrix.CreateTranslation(-0.5f, -0.5f, 0) * ModelProjection;
                }

                Matrix ModelView = Matrix.CreateRotationZ(MathHelper.ToRadians(180)) * Matrix.CreateRotationY(MathHelper.ToRadians(180)) * Matrix.CreateScale(8.5f) * Matrix.CreateTranslation(1500,
                    750, 0);
                SorcererStreetGltf.Draw(CharacterToDraw.Character.GLTFModel, ModelView, ModelProjection, Matrix.CreateScale(1f, 1f, -1f));
            }
            else if (CharacterToDraw.Character.SpriteMap != null)
            {
                X = (int)(2990 * Ratio);
                Y = (int)(1500 * Ratio);
                int SpriteWidthMax = (int)(1000 * Ratio);
                int SpriteHeightMax = (int)(2000 * Ratio);

                g.DrawUnstretched(CharacterToDraw.Character.SpriteMap, X, Y, SpriteWidthMax, SpriteHeightMax, new Vector2(CharacterToDraw.Character.SpriteMap.Width / 2, CharacterToDraw.Character.SpriteMap.Height));
            }
        }
    }
}
