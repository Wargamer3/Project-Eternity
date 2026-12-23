using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    class GamePreparationChangePlayerTeamPopup : ActionPanel
    {
        private const int NumberOfTeams = 4;

        private readonly LobbyQuestionBox SeatQuestion;
        private readonly RoomInformations Room;
        private readonly int SelectedPlayerIndex;

        public GamePreparationChangePlayerTeamPopup(ActionPanelHolder ListActionMenuChoice, LobbyQuestionBox SeatQuestion, RoomInformations Room, int SelectedPlayerIndex)
            : base("Change Player Team Popup", ListActionMenuChoice, false)
        {
            this.SeatQuestion = SeatQuestion;
            this.Room = Room;
            this.SelectedPlayerIndex = SelectedPlayerIndex;
        }

        public override void OnSelect()
        {
            SeatQuestion.Ask("Team of " + Room.ListRoomPlayer[SelectedPlayerIndex].Name, NumberOfTeams);
            SeatQuestion.ListChoice.Add("Red");
            SeatQuestion.ListChoice.Add("Blue");
            SeatQuestion.ListChoice.Add("Yellow");
            SeatQuestion.ListChoice.Add("Green");
            SeatQuestion.ListChoice.Add("Return");
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SeatQuestion.Update();
            if (SeatQuestion.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            if (SeatQuestion.ChosenIndex < NumberOfTeams)
            {
                Room.ListRoomPlayer[SelectedPlayerIndex].TeamIndex = SeatQuestion.ChosenIndex;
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
            return new GamePreparationChangePlayerTeamPopup(ListActionMenuChoice, SeatQuestion, Room, SelectedPlayerIndex);
        }

        protected override void OnCancelPanel()
        {
        }
    }
}
