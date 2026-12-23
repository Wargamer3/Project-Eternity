using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    class GamePreparationChangePlayerTypePopup : ActionPanel
    {
        private readonly LobbyQuestionBox SeatQuestion;
        private readonly RoomInformations Room;
        private readonly int SelectedPlayerIndex;
        private readonly List<Player> ListAvailablePlayer;

        public GamePreparationChangePlayerTypePopup(ActionPanelHolder ListActionMenuChoice, LobbyQuestionBox SeatQuestion, RoomInformations Room, int SelectedPlayerIndex)
            : base("Change Player Type Popup", ListActionMenuChoice, false)
        {
            this.SeatQuestion = SeatQuestion;
            this.Room = Room;
            this.SelectedPlayerIndex = SelectedPlayerIndex;
            ListAvailablePlayer = new List<Player>();
        }

        public override void OnSelect()
        {
            foreach (Player LocalPlayer in PlayerManager.ListLocalPlayer)
            {
                if (!Room.ListRoomPlayer.Contains(LocalPlayer))
                {
                    ListAvailablePlayer.Add(LocalPlayer);
                }
            }

            SeatQuestion.Ask("Seat " + (SelectedPlayerIndex + 1), ListAvailablePlayer.Count + 3);
            foreach (Player AvailablePlayer in ListAvailablePlayer)
            {
                SeatQuestion.ListChoice.Add(AvailablePlayer.Name);
            }

            SeatQuestion.ListChoice.Add("Bot");
            SeatQuestion.ListChoice.Add("Open");
            SeatQuestion.ListChoice.Add("Closed");
            SeatQuestion.ListChoice.Add("Return");
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SeatQuestion.Update();
            if (SeatQuestion.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            if (SeatQuestion.ChosenIndex < ListAvailablePlayer.Count)
            {
                Room.ListRoomPlayer[SelectedPlayerIndex] = ListAvailablePlayer[SeatQuestion.ChosenIndex];
            }
            else
            {
                switch (SeatQuestion.ChosenIndex - ListAvailablePlayer.Count)
                {
                    case 0:
                        Room.ListRoomPlayer[SelectedPlayerIndex] = Room.ListRoomBot[SelectedPlayerIndex];
                        break;

                    case 1:
                        Room.ListRoomPlayer[SelectedPlayerIndex] = null;
                        break;

                    case 2:
                        Room.ListRoomPlayer[SelectedPlayerIndex] = new ClosedPlayer();
                        break;
                }
            }

            RemoveFromPanelList(this);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
            SeatQuestion.Draw(g);
        }

        protected override ActionPanel Copy()
        {
            return new GamePreparationChangePlayerTypePopup(ListActionMenuChoice, SeatQuestion, Room, SelectedPlayerIndex);
        }

        protected override void OnCancelPanel()
        {
        }
    }
}
