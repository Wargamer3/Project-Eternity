using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen.Online;
using static ProjectEternity.GameScreens.BattleMapScreen.GameOptionsSelectMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetLobby : LobbyWhite
    {
        private TextButton ResumeMatchButton;
        private bool CanResumeMatch;

        public SorcererStreetLobby(bool UseOnline)
            : base(UseOnline)
        {
            MapInfo.MapInfoTemplate = new SorcererStreetMapInfo();
            Card.Init();
            MenuHelper.Init(Content);
            CardSymbols.Load(Content);
            IconHolder.Load(Content);
            Card.InitTextParser(Content, CardSymbols.Symbols, Content.Load<Microsoft.Xna.Framework.Graphics.SpriteFont>("Fonts/Arial30"), SorcererStreetMap.TextColor);
        }

        protected override void InitializePlayerCatalogs()
        {
            SorcererStreetBattleParams Params = new SorcererStreetBattleParams(new SorcererStreetBattleContext());
            Params.ActiveParser = new SorcererStreetFormulaParser(Params);
            PlayerManager.DicUnitType = ProjectEternity.Core.Units.Unit.LoadAllUnits();
            PlayerManager.DicRequirement = Params.DicRequirement;
            PlayerManager.DicEffect = Params.DicEffect;
            PlayerManager.DicAutomaticSkillTarget = Params.DicAutomaticSkillTarget;
            PlayerManager.DicManualSkillTarget = Params.DicManualSkillTarget;
        }

        protected override void PopulateGameClientScripts(Dictionary<string, OnlineScript> DicOnlineGameClientScripts)
        {
            base.PopulateGameClientScripts(DicOnlineGameClientScripts);
            DicOnlineGameClientScripts.Add(PlayerInventoryScriptClient.ScriptName, new PlayerInventoryScriptClient());
            DicOnlineGameClientScripts[JoinRoomLocalScriptClient.ScriptName] = new JoinRoomLocalScriptClient(OnlineGameClient, OnlineCommunicationClient, this, false);
        }

        public override void Load()
        {
            base.Load();
            if (PlayerManager.ListLocalPlayer.Count > 0)
            {
                Player LobbyPlayer = (Player)PlayerManager.ListLocalPlayer[0];
                SorcererStreetPlayerUnlockInventory.GlobalBook = LobbyPlayer.Inventory.GlobalBook;
            }

            SorcererStreetPlayerUnlockInventory.EnsureUnlockFileReadingStarted();

            float Ratio = Constants.Height / 2160f;
            ResumeMatchButton = new TextButton(Content, "{{Text:{Font:Oxanium Bold Big}{Centered}{Color:65,70,65,255}Resume Match}}", "Deathmatch/Lobby Menu/Interactive/Button Big Color",
                new Vector2(2084 * Ratio, 384 * Ratio), 4, 1, Ratio, OnButtonOver, ResumeMatch);
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetPlayerUnlockInventory.LoadInventoryAssetsThisFrame();

            base.Update(gameTime);

            CanResumeMatch = OnlineGameClient == null && SuspendedMatch.Exists();
            if (CanResumeMatch)
            {
                ResumeMatchButton.Update(gameTime);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);

            if (CanResumeMatch)
            {
                ResumeMatchButton.Draw(g);
            }
        }

        private void ResumeMatch()
        {
            sndButtonClick.Play();
            sndBGM.Stop();
            SuspendedMatch.Resume(ListGameScreen);
        }

        protected override void InitOfflinePlayer()
        {
            Player NewPlayer = new Player(PlayerManager.OnlinePlayerID, null, OnlinePlayerBase.PlayerTypes.Player, false, 0, true, Color.Blue);

            PlayerManager.ListLocalPlayer.Add(NewPlayer);
            NewPlayer.LoadLocally(GameScreen.ContentFallback);
        }

        protected override void SelectLocalPlayers()
        {
            PushScreen(new SorcererStreetLocalPlayerSelectionScreen());
            sndButtonClick.Play();
        }

        public override CreateRoomScreen CreateARoom()
        {
            SorcererStreetCreateRoomScreen NewScreen = new SorcererStreetCreateRoomScreen(OnlineGameClient, OnlineCommunicationClient);
            PushScreen(NewScreen);
            sndButtonClick.Play();
            return NewScreen;
        }

        public override void OpenInventory()
        {
            PushScreen(new SorcererStreetInventoryScreen((Player)PlayerManager.ListLocalPlayer[0]));
            sndButtonClick.Play();
        }

        public override void OpenShop()
        {
            PushScreen(new ShopScreen(OnlineGameClient));
            sndButtonClick.Play();
        }

        protected override void OpenHelpMenu()
        {
            PushScreen(new IntroPopup(this));
        }

        protected override void OpenOptions()
        {
            if (ScreenOptions.CanChooseScreenSize())
            {
                PushScreen(new ChooseScreenSizeScreen());
                sndButtonClick.Play();
            }
        }
    }
}
