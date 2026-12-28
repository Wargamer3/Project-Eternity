using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetGamePreparationScreen : GamePreparationScreen
    {
        public static Texture2D sprArrowDown;
        public static Texture2D sprIconHuman;
        public static Texture2D sprIconBot;

        private Matrix Projection;

        private ActionPanelHolder ListActionMenuChoice;

        public const int BoxWidth = 325;
        private const int BoxHeight = 410;
        private const int BoxY = 120;
        private const int BookY = 310;
        private const int ListedRefusedCardCount = 5;
        private int DrawY = 35;

        private new SorcererStreetRoomInformations Room;
        private readonly bool IsOfflineRoom;
        private LobbyQuestionBox BookNotice;
        private LobbyQuestionBox SeatQuestion;
        private bool ShowsBookNotice;
        private SeatBookSummary BookSummary;

        public SorcererStreetGamePreparationScreen(BattleMapOnlineClient OnlineGameClient, CommunicationClient OnlineCommunicationClient, RoomInformations Room)
            : base(OnlineGameClient, OnlineCommunicationClient, Room)
        {
            this.Room = (SorcererStreetRoomInformations)Room;
            IsOfflineRoom = OnlineGameClient == null;
            Projection = Matrix.CreateOrthographicOffCenter(0, Constants.Width, Constants.Height, 0, 300, -300);
            if (GameScreen.GraphicsDevice != null && GameScreen.GraphicsDevice.UseHalfPixelOffset)
            {
                Projection = Matrix.CreateTranslation(-0.5f, -0.5f, 0) * Projection;
            }

            ListActionMenuChoice = new ActionPanelHolder();
            SorcererStreetInventoryScreen.CubeBackground = new CubeBackgroundSmall();
        }

        public override void Load()
        {
            base.Load();
            SorcererStreetInventoryScreen.CubeBackground.Load(Content);

            sprArrowDown = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Buttons/Arrow Down");
            sprIconHuman = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Buttons/Icon Human");
            sprIconBot = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Buttons/Icon Bot");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            SpriteFont fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            BookNotice = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            SeatQuestion = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            BookSummary = new SeatBookSummary(Room, Content.Load<SpriteFont>("Fonts/Arial15"), new Rectangle(5, BoxY + BookY, BoxWidth, BoxHeight - BookY));

            ListActionMenuChoice.AddToPanelListAndSelect(new PlayerPreparationDefaultActionPanel(ListActionMenuChoice, SeatQuestion, Room, this));
        }

        public override void Unload()
        {
            base.Unload();
            SorcererStreetInventoryScreen.CubeBackground.Unload();
        }

        public override GameOptionsScreen OpenRoomSettingsScreen()
        {
            GameOptionsScreen NewScreen = new SorcererStreetGameOptionsScreen(Room, this);
            PushScreen(NewScreen);

            return NewScreen;
        }

        protected override void OpenPlayerSettingsScreen()
        {
            PushScreen(new SorcererStreetInventoryScreen((Player)PlayerManager.ListLocalPlayer[0]));
        }

        protected override void StartGame()
        {
            foreach (Player RoomPlayer in Room.ListRoomPlayer)
            {
                if (RoomPlayer == null || RoomPlayer.OnlinePlayerType == OnlinePlayerBase.PlayerTypeNA)
                {
                    continue;
                }

                CardBook PlayedBook = RoomPlayer.Inventory.ActiveBook;
                if (PlayedBook.TotalCards != CardBook.PlayableCardCount)
                {
                    ShowBookNotice(RoomPlayer, "It has " + PlayedBook.TotalCards + " card(s), a match needs exactly " + CardBook.PlayableCardCount + ".");
                    return;
                }

                foreach (SorcererStreetMutator ActiveMutator in Room.ListMutator)
                {
                    List<Card> ListRefusedCard = GetRefusedCards(ActiveMutator, PlayedBook);
                    if (ListRefusedCard.Count > 0)
                    {
                        ShowBookNotice(RoomPlayer, GetRefusedCardsText(ActiveMutator, ListRefusedCard));
                        return;
                    }
                }
            }

            base.StartGame();
        }

        private List<Card> GetRefusedCards(SorcererStreetMutator BookMutator, CardBook PlayedBook)
        {
            List<Card> ListRefusedCard = new List<Card>();
            foreach (CardInfo BookCard in PlayedBook.ListCard)
            {
                if (!BookMutator.IsCardAllowed(Room, BookCard.Card))
                {
                    ListRefusedCard.Add(BookCard.Card);
                }
            }

            return ListRefusedCard;
        }

        private string GetRefusedCardsText(SorcererStreetMutator BookMutator, List<Card> ListRefusedCard)
        {
            string RefusedCardsText = BookMutator.GetAllowedCardsText(Room) + "\nThe book also has:";
            int ListedCardCount = Math.Min(ListedRefusedCardCount, ListRefusedCard.Count);
            for (int C = 0; C < ListedCardCount; ++C)
            {
                RefusedCardsText += "\n" + ListRefusedCard[C].GetNameWithSeries();
            }

            if (ListRefusedCard.Count > ListedCardCount)
            {
                RefusedCardsText += "\nand " + (ListRefusedCard.Count - ListedCardCount) + " more";
            }

            return RefusedCardsText + "\nChange the book, or remove the mutator\n\"" + BookMutator.Name + "\" in the room settings.";
        }

        private void ShowBookNotice(Player RoomPlayer, string BookProblem)
        {
            BookNotice.Ask(RoomPlayer.Name + " uses the book \"" + RoomPlayer.Inventory.ActiveBook.BookName + "\".\n" + BookProblem, 0);
            BookNotice.ListChoice.Add("OK");
            ShowsBookNotice = true;
        }

        protected override void AddPlayersToMap(BattleMap NewMap)
        {
            foreach (Player RoomPlayer in Room.ListRoomPlayer)
            {
                if (RoomPlayer != null && RoomPlayer.OnlinePlayerType != OnlinePlayerBase.PlayerTypeNA)
                {
                    NewMap.AddLocalPlayer(RoomPlayer);
                }
            }
        }

        public override void Update(GameTime gameTime)
        {
            if (ShowsBookNotice)
            {
                BookNotice.Update();
                ShowsBookNotice = BookNotice.ChosenIndex == LobbyQuestionBox.NothingChosen;
                return;
            }

            if (ListActionMenuChoice.HasSubPanels)
            {
                ListActionMenuChoice.Last().Update(gameTime);
                return;
            }

            base.Update(gameTime);
            if (IsOfflineRoom)
            {
                // The lobby may not have had the time to finish before the room opened.
                SorcererStreetPlayerUnlockInventory.LoadInventoryAssetsThisFrame();
                PendingUnlockScreen.CheckForUnlocks(this);
            }

            PendingUnlockScreen.UpdateUnlockScreens(this);
            foreach (Player ActivePlayer in Room.ListRoomPlayer)
            {
                if (ActivePlayer != null && ActivePlayer.OnlinePlayerType != null && ActivePlayer.Inventory != null && ActivePlayer.Inventory.Character != null)
                {
                    if (ActivePlayer.Inventory.Character.Character.GLTFModel != null)
                    {
                        ActivePlayer.Inventory.Character.Character.GLTFModel.PlayAnimation(1);
                        ActivePlayer.Inventory.Character.Character.GLTFModel.Update(gameTime);
                    }
                }
            }

            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().Update(gameTime);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);

            if (ShowsBookNotice)
            {
                BookNotice.Draw(g);
            }
            else if (ListActionMenuChoice.HasSubPanels)
            {
                ListActionMenuChoice.Last().Draw(g);
            }
        }

        protected override void DrawPlayers(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            if (Room.MapName != null)
            {
                if (Room.MapImage != null)
                {
                    g.DrawUnstretched(Room.MapImage, (int)(3260 * Ratio), (int)(140 * Ratio), (int)(800 * Ratio), (int)(450 * Ratio), new Vector2(Room.MapImage.Width / 2, 0));
                }

                DrawY = (int)(1142 * Ratio);
                g.DrawString(fntOxanimumBoldSmall, "Max Die Roll:", new Vector2(2816 * Ratio, DrawY), TextColorDark);
                g.DrawStringRightAligned(fntOxanimumBoldSmall, Room.HighestDieRoll.ToString(), new Vector2(3688 * Ratio, DrawY), TextColorDark);

                DrawY += (int)(74 * Ratio);
                g.DrawString(fntOxanimumBoldSmall, "Goal:", new Vector2(2816 * Ratio, DrawY), TextColorDark);
                g.DrawStringRightAligned(fntOxanimumBoldSmall, Room.MagicGoal.ToString(), new Vector2(3688 * Ratio, DrawY), TextColorDark);
            }

            DrawY = BoxY;
            for (int P = 0; P < Room.ListRoomPlayer.Count; P++)
            {
                int X = 5 + P * BoxWidth;

                g.Draw(GameScreen.sprPixel, new Rectangle(X + 5, DrawY, BoxWidth - 10, BoxHeight + 1), Color.FromNonPremultiplied(Lobby.BackgroundColor.R, Lobby.BackgroundColor.G, Lobby.BackgroundColor.B, 200));
                GameScreen.DrawEmptyBox(g, new Vector2(X, DrawY), BoxWidth, BoxHeight);

                if (Room.ListRoomPlayer[P] == null)
                {
                    g.DrawStringCentered(fntText, "Open", new Vector2(X + BoxWidth / 2, DrawY + 230), Color.White);
                    g.Draw(sprArrowDown, new Vector2(X + BoxWidth - 40, DrawY + 212), Color.White);
                    g.DrawStringCentered(fntText, "", new Vector2(X + BoxWidth / 2, DrawY + 255), Color.White);
                    g.DrawStringCentered(fntText, "", new Vector2(X + BoxWidth / 2, DrawY + 275), Color.White);
                }
                else if (Room.ListRoomPlayer[P].OnlinePlayerType == OnlinePlayerBase.PlayerTypePlayer)
                {
                    Player ActivePlayer = (Player)Room.ListRoomPlayer[P];

                    g.DrawStringCentered(fntText, ActivePlayer.Name, new Vector2(X + BoxWidth / 2, DrawY + 230), Color.White);
                    GameScreen.DrawEmptyBox(g, new Vector2(X + BoxWidth / 2 - sprIconHuman.Width / 2 - 5, DrawY + 177), sprIconHuman.Width + 5, sprIconHuman.Height + 5);
                    g.Draw(sprIconHuman, new Vector2(X + BoxWidth / 2 - sprIconHuman.Width / 2, DrawY + 180), Color.White);
                    g.Draw(sprArrowDown, new Vector2(X + BoxWidth - 40, DrawY + 212), Color.White);
                    g.Draw(sprArrowDown, new Vector2(X + BoxWidth - 40, DrawY + 212 + 25), Color.White);
                    g.Draw(sprArrowDown, new Vector2(X + BoxWidth - 40, DrawY + 212 + 25 * 2), Color.White);
                    if (ActivePlayer.TeamIndex == 0)
                    {
                        g.DrawStringCentered(fntText, "Red Team", new Vector2(X + BoxWidth / 2, DrawY + 255), Color.White);
                    }
                    else if (ActivePlayer.TeamIndex == 1)
                    {
                        g.DrawStringCentered(fntText, "Blue Team", new Vector2(X + BoxWidth / 2, DrawY + 255), Color.White);
                    }
                    else if (ActivePlayer.TeamIndex == 2)
                    {
                        g.DrawStringCentered(fntText, "Yellow Team", new Vector2(X + BoxWidth / 2, DrawY + 255), Color.White);
                    }
                    else if (ActivePlayer.TeamIndex == 3)
                    {
                        g.DrawStringCentered(fntText, "Green Team", new Vector2(X + BoxWidth / 2, DrawY + 255), Color.White);
                    }
                    g.DrawStringCentered(fntText, "Configure", new Vector2(X + BoxWidth / 2, DrawY + 280), Color.White);
                }
                else if (Room.ListRoomPlayer[P].OnlinePlayerType == OnlinePlayerBase.PlayerTypeBot)
                {
                    Player ActivePlayer = (Player)Room.ListRoomPlayer[P];

                    g.DrawStringCentered(fntText, ActivePlayer.Name, new Vector2(X + BoxWidth / 2, DrawY + 230), Color.White);
                    GameScreen.DrawEmptyBox(g, new Vector2(X + BoxWidth / 2 - sprIconBot.Width / 2 - 5, DrawY + 177), sprIconBot.Width + 5, sprIconBot.Height + 5);
                    g.Draw(sprIconBot, new Vector2(X + BoxWidth / 2 - sprIconBot.Width / 2, DrawY + 180), Color.White);
                    g.Draw(sprArrowDown, new Vector2(X + BoxWidth - 40, DrawY + 212), Color.White);
                    g.Draw(sprArrowDown, new Vector2(X + BoxWidth - 40, DrawY + 212 + 25), Color.White);
                    g.Draw(sprArrowDown, new Vector2(X + BoxWidth - 40, DrawY + 212 + 25 * 2), Color.White);
                    if (ActivePlayer.TeamIndex == 0)
                    {
                        g.DrawStringCentered(fntText, "Red Team", new Vector2(X + BoxWidth / 2, DrawY + 255), Color.White);
                    }
                    else if (ActivePlayer.TeamIndex == 1)
                    {
                        g.DrawStringCentered(fntText, "Blue Team", new Vector2(X + BoxWidth / 2, DrawY + 255), Color.White);
                    }
                    else if (ActivePlayer.TeamIndex == 2)
                    {
                        g.DrawStringCentered(fntText, "Yellow Team", new Vector2(X + BoxWidth / 2, DrawY + 255), Color.White);
                    }
                    else if (ActivePlayer.TeamIndex == 3)
                    {
                        g.DrawStringCentered(fntText, "Green Team", new Vector2(X + BoxWidth / 2, DrawY + 255), Color.White);
                    }
                    g.DrawStringCentered(fntText, "Configure", new Vector2(X + BoxWidth / 2, DrawY + 280), Color.White);
                }
                else
                {
                    g.DrawStringCentered(fntText, "Closed", new Vector2(X + BoxWidth / 2, DrawY + 230), Color.White);
                    g.Draw(sprArrowDown, new Vector2(X + BoxWidth - 40, DrawY + 212), Color.White);
                    g.DrawStringCentered(fntText, "", new Vector2(X + BoxWidth / 2, DrawY + 255), Color.White);
                    g.DrawStringCentered(fntText, "", new Vector2(X + BoxWidth / 2, DrawY + 275), Color.White);
                }
            }

            BookSummary.Draw(g);

            if (ListActionMenuChoice.HasMainPanel && !ListActionMenuChoice.HasSubPanels)
            {
                ListActionMenuChoice.Last().Draw(g);
            }

            DrawY = BoxY;

            g.End();
            g.Begin();

            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
            g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
            GameScreen.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.White, 1f, 0);

            if (!IsOnTop)
            {
                return;
            }

            for (int P = 0; P < Room.ListRoomPlayer.Count; P++)
            {
                if (Room.ListRoomPlayer[P] == null)
                {
                    continue;
                }
                else if (Room.ListRoomPlayer[P].OnlinePlayerType == OnlinePlayerBase.PlayerTypeBot || Room.ListRoomPlayer[P].OnlinePlayerType == OnlinePlayerBase.PlayerTypePlayer)
                {
                    Player ActivePlayer = (Player)Room.ListRoomPlayer[P];
                    float X = 5 + P * BoxWidth;
                    DrawCharacterPreview(g, ActivePlayer, (int)(X + BoxWidth / 2), DrawY + 170);
                }
            }
        }

        private void DrawCharacterPreview(CustomSpriteBatch g, Player ActivePlayer, int X, int Y)
        {
            float Ratio = Constants.Height / 2160f;

            if (ActivePlayer.Inventory.Character.Character.GLTFModel != null)
            {
                g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
                SorcererStreetGltf.Draw(ActivePlayer.Inventory.Character.Character.GLTFModel, SorcererStreetGltf.Portrait(0.6f, X, Y), SorcererStreetGltf.PortraitProjection(-300, 300), Matrix.Identity);
            }
            else if (ActivePlayer.Inventory.Character.Character.SpriteMap != null)
            {
                int SpriteWidthMax = (int)(220 * Ratio);
                int SpriteHeightMax = (int)(300 * Ratio);

                g.DrawUnstretched(ActivePlayer.Inventory.Character.Character.SpriteMap, X, Y, SpriteWidthMax, SpriteHeightMax, new Vector2(ActivePlayer.Inventory.Character.Character.SpriteMap.Width / 2, ActivePlayer.Inventory.Character.Character.SpriteMap.Height));
            }
        }
    }

    public class SorcererStreetLocalPlayerSelectionScreen : LocalPlayerSelectionScreen
    {
        public SorcererStreetLocalPlayerSelectionScreen()
        {
        }

        protected override OnlinePlayerBase GetNewPlayer()
        {
            Player NewPlayer = new Player(PlayerManager.OnlinePlayerID, "Player " + (PlayerManager.ListLocalPlayer.Count + 1), OnlinePlayerBase.PlayerTypes.Player, false, 0, true, Color.Blue);

            if (!File.Exists(ProjectEternity.Core.ContentPaths.GetUserPath("User data/Profiles/" + NewPlayer.SaveFileFolder + NewPlayer.Name + ".bin")))
            {
                NewPlayer.InitFirstTimeInventory();
                NewPlayer.SaveLocally();
            }
            else
            {
                NewPlayer.LoadLocally(GameScreen.ContentFallback);
            }

            return NewPlayer;
        }
    }

    public class SorcererStreetGameOptionsScreen : GameOptionsScreen
    {
        public SorcererStreetGameOptionsScreen(RoomInformations Room, GamePreparationScreen Owner)
            : base(Room, Owner)
        {
        }

        protected override GameScreen GetGametypeScreen()
        {
            return new SorcererStreetGameOptionsGametypeScreen(Room, this);
        }
    }

    public class SorcererStreetGameOptionsGametypeScreen : GameOptionsGametypeScreen
    {
        public SorcererStreetGameOptionsGametypeScreen(RoomInformations Room, GameOptionsScreen Owner)
            : base(Room, Owner)
        {
        }

        protected override void LoadGameTypes()
        {
            GameModeInfo GametypeCampaign = new GameModeInfo(CampaignGameInfo.ModeName, CampaignGameInfo.ModeDescription, GameModeInfo.CategoryPVE, true, null);

            bool HasWonChapter = PlayerManager.ListLocalPlayer[0].Records.DicCampaignLevelInformation.Count > 0;
            GameModeInfo GametypeArcade = new GameModeInfo(ArcadeGameInfo.ModeName, ArcadeGameInfo.ModeDescription, GameModeInfo.CategoryPVE, HasWonChapter, null);

            GameModeInfo GametypeDeathmatch = new GameModeInfo(DeathmatchGameInfo.ModeName, DeathmatchGameInfo.ModeDescription, GameModeInfo.CategoryPVP, true, null);

            switch (Room.GameMode)
            {
                case ArcadeGameInfo.ModeName:
                    SelectedGametype = GametypeArcade;
                    break;

                case DeathmatchGameInfo.ModeName:
                    SelectedGametype = GametypeDeathmatch;
                    break;

                default:
                    SelectedGametype = GametypeCampaign;
                    break;
            }

            ArrayGametypeCategory = new GametypeCategory[2];
            ArrayGametypeCategory[0] = new GametypeCategory("PVE", new GameModeInfo[] { GametypeCampaign, GametypeArcade });
            ArrayGametypeCategory[1] = new GametypeCategory("PVP", new GameModeInfo[]
            {
                GametypeDeathmatch,
            });
        }
    }
}
