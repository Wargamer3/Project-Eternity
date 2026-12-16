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
        private Texture2D sprScrollbarBackground;
        private Texture2D sprScrollbar;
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

        private const int ScrollbarWidth = 20;
        private int FirstPortraitRow;
        private int VisiblePortraitRows;
        private int ScrollbarDragOffset = -1;
        private Rectangle ScrollbarTrack;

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
            ScrollbarTrack = new Rectangle(CharacterMenuX + BoxPerLine * BoxWidth + 4, CharacterMenuY, ScrollbarWidth, (VisiblePortraitRows - 1) * LineHeight + BoxHeight);
            ScrollToSelectedCharacter();
            int DrawX = (int)(Constants.Width - 502 * Ratio);
            int DrawY = (int)(100 * Ratio);
            ReturnToLobbyButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Big}{Centered}{Color:65,70,65,255}Return To Lobby}}", "Deathmatch/Lobby Menu/Interactive/Button Back To Lobby", new Vector2(DrawX, DrawY), 4, 1, Ratio, OnButtonOver, SelectBackToLobbyButton);
            sprScrollbarBackground = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Scrollbar Background");
            sprScrollbar = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Scrollbar Bar");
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

        public override void Update(GameTime gameTime)
        {
            foreach (IUIElement ActiveButton in ArrayUIElement)
            {
                ActiveButton.Update(gameTime);
            }

            UpdatePortraitScrollbar();
            UpdateCharacterSelection();
            UpdateCharacterSkinSelection();

            int HoveredPortrait = GetCharacterUnderMouse(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y);
            PlayerCharacterInfo PreviewCharacter = ActivePlayer.Inventory.Character;
            if (HoveredPortrait >= GetFirstCharacterIndex())
            {
                PreviewCharacter = CurrentContainer.ListCharacter[HoveredPortrait - GetFirstCharacterIndex()];
            }
            PreviewCharacter.Character.LoadCharacterModel(Content);
            foreach (PlayerCharacterSkin OwnedSkin in PreviewCharacter.ListOwnedUnitSkin)
            {
                if (OwnedSkin.CharacterSkin == null)
                {
                    OwnedSkin.CharacterSkin = new PlayerCharacter(OwnedSkin.SkinRelativePath, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                }
            }

#if !WINDOWS_UAP
            if (PreviewCharacter.Character.FbxModel != null)
            {
                PreviewCharacter.Character.FbxModel.Update(gameTime);
            }
            else
#endif
            if (PreviewCharacter.Character.GLTFModel != null)
            {
                PreviewCharacter.Character.GLTFModel.PlayAnimation(0);
                PreviewCharacter.Character.GLTFModel.Update(gameTime);
            }

            if (KeyboardHelper.KeyPressed(Microsoft.Xna.Framework.Input.Keys.Escape))
            {
                RemoveScreen(this);
            }
        }

        private void SetPlayer(Player ActivePlayer)
        {
            this.ActivePlayer = ActivePlayer;
            CurrentContainer = ActivePlayer.Inventory.RootCharacterContainer;
            ListLastContainer.Clear();

            FirstPortraitRow = 0;
            ScrollbarDragOffset = -1;
            if (BoxPerLine > 0)
            {
                ScrollToSelectedCharacter();
            }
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

        private int GetLastScrollRow()
        {
            int PortraitCount = GetFirstCharacterIndex() + CurrentContainer.ListCharacter.Count;
            return Math.Max(0, (PortraitCount + BoxPerLine - 1) / BoxPerLine - VisiblePortraitRows);
        }

        private void ScrollToSelectedCharacter()
        {
            int CharacterIndex = CurrentContainer.ListCharacter.IndexOf(ActivePlayer.Inventory.Character);
            if (CharacterIndex >= 0)
            {
                int SelectedRow = (GetFirstCharacterIndex() + CharacterIndex) / BoxPerLine;
                FirstPortraitRow = Math.Max(0, SelectedRow - VisiblePortraitRows + 1);
            }
        }

        private Rectangle GetScrollbarThumb(int LastRow)
        {
            int Height = Math.Max(ScrollbarWidth, ScrollbarTrack.Height * VisiblePortraitRows / (VisiblePortraitRows + LastRow));
            int Top = ScrollbarTrack.Y;
            if (LastRow > 0)
            {
                Top += FirstPortraitRow * (ScrollbarTrack.Height - Height) / LastRow;
            }
            return new Rectangle(ScrollbarTrack.X, Top, ScrollbarWidth, Height);
        }

        private void UpdatePortraitScrollbar()
        {
            int LastRow = GetLastScrollRow();
            if (LastRow == 0)
            {
                FirstPortraitRow = 0;
                ScrollbarDragOffset = -1;
                return;
            }

            int MouseX = MouseHelper.MouseStateCurrent.X;
            int MouseY = MouseHelper.MouseStateCurrent.Y;
            Rectangle Thumb = GetScrollbarThumb(LastRow);
            if (MouseHelper.InputLeftButtonPressed() && ScrollbarTrack.Contains(MouseX, MouseY))
            {
                ScrollbarDragOffset = Thumb.Height / 2;
                if (Thumb.Contains(MouseX, MouseY))
                {
                    ScrollbarDragOffset = MouseY - Thumb.Y;
                }
            }

            if (ScrollbarDragOffset >= 0 && MouseHelper.InputLeftButtonHold())
            {
                int Travel = ScrollbarTrack.Height - Thumb.Height;
                int Position = Math.Max(0, Math.Min(Travel, MouseY - ScrollbarTrack.Y - ScrollbarDragOffset));
                FirstPortraitRow = (Position * LastRow + Travel / 2) / Travel;
            }
            else
            {
                ScrollbarDragOffset = -1;
                if (MouseX >= CharacterMenuX && MouseX < ScrollbarTrack.Right && MouseY >= CharacterMenuY && MouseY < ScrollbarTrack.Bottom)
                {
                    int Wheel = MouseHelper.InputMouseWheelValue();
                    if (Wheel != 0)
                    {
                        int Rows = Math.Max(1, Math.Abs(Wheel) / 120);
                        FirstPortraitRow = Math.Max(0, Math.Min(LastRow, FirstPortraitRow - Math.Sign(Wheel) * Rows));
                    }
                }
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
            }
        }

        private void UpdateCharacterSelection()
        {
            if (MouseHelper.InputLeftButtonPressed())
            {
                int SelectedCharacterIndex = GetCharacterUnderMouse(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y);

                if (SelectedCharacterIndex < 0)
                {
                    return;
                }

                if (ListLastContainer.Count > 0)
                {
                    --SelectedCharacterIndex;
                }

                if (SelectedCharacterIndex == -1)
                {
                    CurrentContainer = ListLastContainer[ListLastContainer.Count - 1];
                    ListLastContainer.RemoveAt(ListLastContainer.Count - 1);
                    FirstPortraitRow = 0;
                }
                else if (SelectedCharacterIndex >= CurrentContainer.ListFolder.Count)
                {
                    ActivePlayer.Inventory.Character = CurrentContainer.ListCharacter[SelectedCharacterIndex - CurrentContainer.ListFolder.Count];
                }
                else
                {
                    ListLastContainer.Add(CurrentContainer);
                    CurrentContainer = CurrentContainer.ListFolder[SelectedCharacterIndex];
                    FirstPortraitRow = 0;
                }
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
            }
        }

        private int GetCharacterUnderMouse(int MouseX, int MouseY)
        {
            if (MouseX < CharacterMenuX || MouseX >= CharacterMenuX + BoxPerLine * BoxWidth || MouseY < CharacterMenuY || MouseY >= ScrollbarTrack.Bottom)
            {
                return -1;
            }

            int PortraitX = MouseX - CharacterMenuX;
            int PortraitY = MouseY - CharacterMenuY;
            int SpriteOffset = (BoxWidth - SpriteBoxWidth) / 2;
            int ColumnX = PortraitX % BoxWidth;
            int RowY = PortraitY % LineHeight;
            int PortraitIndex = (FirstPortraitRow + PortraitY / LineHeight) * BoxPerLine + PortraitX / BoxWidth;
            if (ColumnX < SpriteOffset || RowY < 4 || RowY >= BoxHeight || PortraitIndex >= GetFirstCharacterIndex() + CurrentContainer.ListCharacter.Count)
            {
                return -1;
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
            int PortraitCount = FirstCharacter + CurrentContainer.ListCharacter.Count;
            int PortraitEnd = Math.Min(PortraitCount, FirstPortrait + VisiblePortraitRows * BoxPerLine);
            int HoveredPortrait = GetCharacterUnderMouse(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y);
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
                    if (P == HoveredPortrait)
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
                if (P == HoveredPortrait)
                {
                    CharacterToDraw = PortraitCharacter;
                    g.Draw(sprPixel, new Rectangle(FinalX, FinalY, BoxWidth, BoxHeight), Color.FromNonPremultiplied(255, 255, 255, 127));
                }
            }

            if (HoveredPortrait >= FirstCharacter)
            {
                int HoverX = X + HoveredPortrait % BoxPerLine * BoxWidth;
                int HoverY = Y + (HoveredPortrait / BoxPerLine - FirstPortraitRow) * LineHeight + BoxHeight;
                DrawBox(g, new Vector2(HoverX - 10, HoverY), BoxWidth + 30, 25, Color.Black);
                g.DrawStringMiddleAligned(fntMenuText, CharacterToDraw.Character.Name, new Vector2(HoverX + 5 + BoxWidth / 2, HoverY), Color.White);
            }

            g.Draw(sprScrollbarBackground, ScrollbarTrack, Color.White);
            g.Draw(sprScrollbar, GetScrollbarThumb(GetLastScrollRow()), Color.White);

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

            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Constants.Width, Constants.Height, 0, 300, -300);
            // DirectX 11 leaves UseHalfPixelOffset off. The XNA -0.5 shift samples each tile on a texel edge.
            if (g.GraphicsDevice.UseHalfPixelOffset)
            {
                Projection = Matrix.CreateTranslation(-0.5f, -0.5f, 0) * Projection;
            }

            g.End();
            g.Begin();

#if !WINDOWS_UAP
            if (CharacterToDraw.Character.FbxModel != null)
            {
                g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
                g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
                // This FBX is already portrait-sized and Y-up. Scale(-1) turns it upright and reverses winding so CullCounterClockwise keeps the outside.
                Matrix ModelView = Matrix.CreateRotationZ(MathHelper.ToRadians(0)) * Matrix.CreateRotationY(MathHelper.ToRadians(0)) * Matrix.CreateScale(-1f) * Matrix.CreateTranslation(1500, 750, 0);
                CharacterToDraw.Character.FbxModel.Draw(ModelView, Projection, Matrix.Identity);
            }
            else
#endif
            if (CharacterToDraw.Character.GLTFModel != null)
            {
                g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
                g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
                // The shared projection keeps the old models. Its near plane is positive Z, which put this face behind the robe.
                Matrix ModelProjection = Matrix.CreateOrthographicOffCenter(0, Constants.Width, Constants.Height, 0, -300, 300);
                if (g.GraphicsDevice.UseHalfPixelOffset)
                {
                    ModelProjection = Matrix.CreateTranslation(-0.5f, -0.5f, 0) * ModelProjection;
                }

                Matrix ModelView = Matrix.CreateRotationZ(MathHelper.ToRadians(180)) * Matrix.CreateRotationY(MathHelper.ToRadians(180)) * Matrix.CreateScale(8.5f) * Matrix.CreateTranslation(1500,
                    750, 0);
                // Preserve the old renderer's Z reflection and the winding expected by the local renderer.
                SorcererStreetGltf.Draw(CharacterToDraw.Character.GLTFModel, ModelView, ModelProjection, Matrix.CreateScale(1f, 1f, -1f));
            }
            else if (CharacterToDraw.Character.Unit3DModel != null)
            {
                g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
                g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
                CharacterToDraw.Character.Unit3DModel.Draw3D(g.GraphicsDevice, Matrix.CreateRotationZ(MathHelper.ToRadians(180)) * Matrix.CreateRotationY(MathHelper.ToRadians(180)) * Matrix.CreateScale(2.5f) * Matrix.CreateTranslation(1500, 750, 0), Projection, Matrix.Identity);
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
