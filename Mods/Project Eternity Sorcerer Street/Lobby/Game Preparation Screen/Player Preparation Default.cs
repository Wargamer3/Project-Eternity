using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    class PlayerPreparationDefaultActionPanel : ActionPanel
    {
        private readonly LobbyQuestionBox SeatQuestion;
        protected readonly RoomInformations Room;
        private readonly GameScreen Owner;
        private readonly int BoxWidth;
        private int DrawY = 120;
        private int SelectedPlayerIndex = -1;

        public PlayerPreparationDefaultActionPanel(ActionPanelHolder ListActionMenuChoice, LobbyQuestionBox SeatQuestion, RoomInformations Room, GameScreen Owner)
            : base("Player Preparation Default", ListActionMenuChoice, false)
        {
            this.SeatQuestion = SeatQuestion;
            this.Room = Room;
            this.Owner = Owner;

            BoxWidth = SorcererStreetGamePreparationScreen.BoxWidth;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SelectedPlayerIndex = -1;
            for (int P = 0; P < Room.ListRoomPlayer.Count; P++)
            {
                int X = 15 + P * BoxWidth;

                if (MouseHelper.MouseStateCurrent.X >= X && MouseHelper.MouseStateCurrent.X <= X + BoxWidth - 20 && MouseHelper.MouseStateCurrent.Y >= DrawY + 215
                    && MouseHelper.MouseStateCurrent.Y < DrawY + 240)
                {
                    SelectedPlayerIndex = P;

                    if (MouseHelper.InputLeftButtonPressed() && Room.ListRoomBot.Count > 0)
                    {//Change player type to Bot/Closed/Open
                        ListActionMenuChoice.AddToPanelListAndSelect(new GamePreparationChangePlayerTypePopup(ListActionMenuChoice, SeatQuestion, Room, SelectedPlayerIndex));
                    }
                }
                else if (IsSeatTaken(P) && MouseHelper.MouseStateCurrent.X >= X && MouseHelper.MouseStateCurrent.X <= X + BoxWidth - 20
                    && MouseHelper.MouseStateCurrent.Y >= DrawY + 240 && MouseHelper.MouseStateCurrent.Y < DrawY + 265)
                {
                    SelectedPlayerIndex = P;

                    if (MouseHelper.InputLeftButtonPressed())
                    {//Configure team
                        ListActionMenuChoice.AddToPanelListAndSelect(new GamePreparationChangePlayerTeamPopup(ListActionMenuChoice, SeatQuestion, Room, SelectedPlayerIndex));
                    }
                }
                else if (IsSeatTaken(P) && MouseHelper.MouseStateCurrent.X >= X && MouseHelper.MouseStateCurrent.X <= X + BoxWidth - 20
                    && MouseHelper.MouseStateCurrent.Y >= DrawY + 265 && MouseHelper.MouseStateCurrent.Y < DrawY + 290)
                {
                    SelectedPlayerIndex = P;

                    if (MouseHelper.InputLeftButtonPressed())
                    {//Configure player
                        ListActionMenuChoice.AddToPanelListAndSelect(new GamePreparationConfigurePlayerPopup(ListActionMenuChoice, SeatQuestion, Room, SelectedPlayerIndex, Owner));
                    }
                }
            }
        }

        private bool IsSeatTaken(int SeatIndex)
        {
            return Room.ListRoomPlayer[SeatIndex] != null && Room.ListRoomPlayer[SeatIndex].OnlinePlayerType != OnlinePlayerBase.PlayerTypeNA;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (SelectedPlayerIndex >= 0 && Room.ListRoomBot.Count > 0)
            {
                if (MouseHelper.MouseStateCurrent.Y >= DrawY + 265)
                {
                    g.Draw(GameScreen.sprPixel, new Rectangle(15 + SelectedPlayerIndex * BoxWidth, DrawY + 265, BoxWidth - 20, 25), Color.FromNonPremultiplied(255, 255, 255, 127));
                }
                else if (MouseHelper.MouseStateCurrent.Y >= DrawY + 240)
                {
                    g.Draw(GameScreen.sprPixel, new Rectangle(15 + SelectedPlayerIndex * BoxWidth, DrawY + 240, BoxWidth - 20, 25), Color.FromNonPremultiplied(255, 255, 255, 127));
                }
                else
                {
                    g.Draw(GameScreen.sprPixel, new Rectangle(15 + SelectedPlayerIndex * BoxWidth, DrawY + 215, BoxWidth - 20, 25), Color.FromNonPremultiplied(255, 255, 255, 127));
                }
            }
        }

        protected override ActionPanel Copy()
        {
            return new PlayerPreparationDefaultActionPanel(ListActionMenuChoice, SeatQuestion, Room, Owner);
        }

        protected override void OnCancelPanel()
        {
        }
    }
}
