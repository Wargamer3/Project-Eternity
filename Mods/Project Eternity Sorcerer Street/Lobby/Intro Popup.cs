using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Scripts;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class IntroPopup : GameScreen
    {
        private TextButton ConfirmButton;
        private TextButton CancelButton;

        private IUIElement[] ArrayUIElement;

        private FMODSound sndButtonOver;
        private FMODSound sndButtonClick;

        private SpriteFont fntOxanimumBoldBigger;
        private SpriteFont fntOxanimumLightBigger;

        private Texture2D sprPopup;

        private double AnimationCounter;

        private SorcererStreetLobby Owner;
        private LobbyVisualNovel Intro;
        private SorcererStreetCreateRoomScreen IntroCreateRoomScreen;
        private SorcererStreetGamePreparationScreen PreparationScreen;
        private SorcererStreetGameOptionsScreen OptionScreen;
        private SorcererStreetGameOptionsGametypeScreen GameModeSelectionScreen;
        private BattleMapScreen.GameOptionsSelectMapScreen GameMapSelectionScreen;
        private GameScreen ShownScreen;

        public class LobbyVisualNovel : VisualNovelScreen.VisualNovel
        {
            public LobbyVisualNovel(string VisualNovelPath)
                : base(VisualNovelPath, new Dictionary<string, CutsceneScript>())
            {
            }

            public override void Load()
            {
                base.Load();
                fntFinlanderFont = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            }

            protected override void DrawTextBox(CustomSpriteBatch g, int X, int Y)
            {
                g.Draw(sprPixel, new Rectangle(X, Y, Constants.Width, Constants.Height - Y), Color.FromNonPremultiplied(65, 70, 65, 240));
            }
        }

        public IntroPopup(SorcererStreetLobby Owner)
        {
            this.Owner = Owner;
            RequireFocus = false;
            RequireDrawFocus = true;
        }

        public override void Load()
        {
            fntOxanimumBoldBigger = Content.Load<SpriteFont>("Fonts/Oxanium Bold Bigger");
            fntOxanimumLightBigger = Content.Load<SpriteFont>("Fonts/Oxanium Light Bigger");

            sprPopup = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Shop/Frame Confirm Buy");

            sndButtonOver = new FMODSound(FMODSystem, "Content/Triple Thunder/Menus/SFX/Button Over.wav");
            sndButtonClick = new FMODSound(FMODSystem, "Content/Triple Thunder/Menus/SFX/Button Click.wav");

            float Ratio = Constants.Height / 2160f;
            int DrawX = (int)(Constants.Width / 2 - 300 * Ratio);
            int DrawY = Constants.Height / 2 - (int)(sprPopup.Height * Ratio / 2) + (int)(750 * Ratio);
            ConfirmButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Bigger}{Centered}{Color:65,70,65,255}Read}}", "Deathmatch/Lobby Menu/Interactive/Button Color", new Vector2(DrawX, DrawY), 4, 1, Ratio, OnButtonOver, StartIntro);

            DrawX = (int)(Constants.Width / 2 + 300 * Ratio);
            CancelButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Bigger}{Centered}{Color:243, 243, 243, 255}Skip}}", "Deathmatch/Lobby Menu/Interactive/Button Close", new Vector2(DrawX, DrawY), 4, 1, Ratio, OnButtonOver, Cancel);

            ArrayUIElement = new IUIElement[]
            {
                ConfirmButton, CancelButton,
            };
        }

        public void OnIntroFrameChanged()
        {
            switch (Intro.TimelineIndex)
            {
                case 2:
                    IntroCreateRoomScreen = (SorcererStreetCreateRoomScreen)Owner.CreateARoom();
                    MoveIntroToTop();
                    break;

                case 3:
                    PreparationScreen = (SorcererStreetGamePreparationScreen)IntroCreateRoomScreen.CreateRoom();
                    MoveIntroToTop();
                    break;

                case 7:
                    OptionScreen = (SorcererStreetGameOptionsScreen)PreparationScreen.OpenRoomSettingsScreen();
                    GameModeSelectionScreen = (SorcererStreetGameOptionsGametypeScreen)OptionScreen.ArrayOptionTab[0];
                    GameMapSelectionScreen = (BattleMapScreen.GameOptionsSelectMapScreen)OptionScreen.ArrayOptionTab[1];
                    MoveIntroToTop();
                    break;

                case 9:
                    GameModeSelectionScreen.SelectGametype(1, 0);
                    break;

                case 10:
                    OptionScreen.SelectMapButton.Select();
                    OptionScreen.OnSelectMapTabPressed();
                    break;

                case 11:
                    GameMapSelectionScreen.SelectMap("Deathmatch/Saga/Santana Village");
                    break;

                case 12:
                    OptionScreen.OnClosePressed();
                    GameModeSelectionScreen = null;
                    GameMapSelectionScreen = null;
                    OptionScreen = null;
                    break;

                case 15:
                    LeaveRoom();
                    break;

                case 16:
                    Owner.OpenShop();
                    ShowUnderIntro(ListGameScreen[0]);
                    break;

                case 21:
                    RemoveScreen(ShownScreen);
                    break;

                case 22:
                    Owner.OpenInventory();
                    ShowUnderIntro(ListGameScreen[0]);
                    break;
            }
        }

        private void MoveIntroToTop()
        {
            ListGameScreen.Remove(Intro);
            ListGameScreen.Insert(0, Intro);
        }

        private void ShowUnderIntro(GameScreen OpenedScreen)
        {
            ShownScreen = OpenedScreen;
            ShownScreen.RequireDrawFocus = false;
            MoveIntroToTop();
        }

        private void LeaveRoom()
        {
            PreparationScreen.ReturnToLobby();
            PreparationScreen = null;
            Owner.sndBGM.PlayAsBGM();
        }

        private void CloseIntro()
        {
            if (PreparationScreen != null)
            {
                LeaveRoom();
            }

            for (int S = 0; ListGameScreen[S] != Owner; S++)
            {
                RemoveScreen(S);
            }

            RemoveScreen(this);
        }

        private void OnButtonOver()
        {
            sndButtonOver.Play();
        }

        private void StartIntro()
        {
            ArrayUIElement = new IUIElement[0];
            sndButtonClick.Play();

            Intro = new LobbyVisualNovel("Sorcerer Street/MP Intro");
            Intro.OnVisualNovelFrameChanged += OnIntroFrameChanged;
            Intro.OnVisualNovelEnded += CloseIntro;
            PushScreen(Intro);

            ListGameScreen.Remove(this);
            ListGameScreen.Add(this);
        }

        private void Cancel()
        {
            sndButtonClick.Play();
            RemoveScreen(this);
        }

        public override void Update(GameTime gameTime)
        {
            foreach (IUIElement ActiveButton in ArrayUIElement)
            {
                ActiveButton.Update(gameTime);
            }

            if (Intro != null)
            {
                if (InputHelper.InputCancelPressed())
                {
                    CloseIntro();
                    return;
                }

                if (Owner.OnlineGameClient == null)
                {
                    PendingUnlockScreen.CheckForUnlocks(this);
                }

                AnimationCounter += gameTime.ElapsedGameTime.TotalSeconds * 1.8;

                switch (Intro.TimelineIndex)
                {
                    case 4:
                        if (((int)AnimationCounter) % 2 == 0)
                        {
                            PreparationScreen.RoomSettingButton.Hover();
                        }
                        else
                        {
                            PreparationScreen.RoomSettingButton.Unselect();
                        }
                        break;

                    case 5:
                        PreparationScreen.RoomSettingButton.Unselect();
                        break;

                    case 6:
                        PreparationScreen.RoomSettingButton.Hover();
                        break;

                    case 15:
                        if (((int)AnimationCounter) % 2 == 0)
                        {
                            Owner.ShopButton.Hover();
                        }
                        else
                        {
                            Owner.ShopButton.Unselect();
                        }
                        break;

                    case 21:
                        if (((int)AnimationCounter) % 2 == 0)
                        {
                            Owner.InventoryButton.Hover();
                        }
                        else
                        {
                            Owner.InventoryButton.Unselect();
                        }
                        break;
                }
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color TextColor = Color.FromNonPremultiplied(74, 79, 74, 255);

            int DrawX = Constants.Width / 2 - (int)(sprPopup.Width * Ratio / 2);
            int DrawY = Constants.Height / 2 - (int)(sprPopup.Height * Ratio / 2);

            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), Color.FromNonPremultiplied(255, 255, 255, 50));

            g.Draw(sprPopup, new Vector2(DrawX, DrawY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);

            g.DrawStringCentered(fntOxanimumBoldBigger, "INTRODUCTION", new Vector2(Constants.Width / 2, DrawY + 120 * Ratio), Color.White);

            g.DrawStringCentered(fntOxanimumLightBigger, "Learn how to use the menus of the game.", new Vector2(Constants.Width / 2, DrawY + 300 * Ratio), TextColor);

            g.DrawStringCentered(fntOxanimumLightBigger, "Would you like to read the introduction?", new Vector2(Constants.Width / 2, DrawY + 520 * Ratio), TextColor);

            foreach (IUIElement ActiveButton in ArrayUIElement)
            {
                ActiveButton.Draw(g);
            }
        }
    }
}
