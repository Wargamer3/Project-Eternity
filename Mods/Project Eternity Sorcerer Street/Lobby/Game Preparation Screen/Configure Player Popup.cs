using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    class GamePreparationConfigurePlayerPopup : ActionPanel
    {
        private const int BotChoiceCount = 2;

        private readonly LobbyQuestionBox SeatQuestion;
        private readonly RoomInformations Room;
        private readonly GameScreen Owner;
        private readonly int SelectedPlayerIndex;

        public GamePreparationConfigurePlayerPopup(ActionPanelHolder ListActionMenuChoice, LobbyQuestionBox SeatQuestion, RoomInformations Room, int SelectedPlayerIndex, GameScreen Owner)
            : base("Configure Player Popup", ListActionMenuChoice, false)
        {
            this.SeatQuestion = SeatQuestion;
            this.Room = Room;
            this.SelectedPlayerIndex = SelectedPlayerIndex;
            this.Owner = Owner;
        }

        public override void OnSelect()
        {
            int FirstPlayerChoiceIndex = GetFirstPlayerChoiceIndex();
            SeatQuestion.Ask("Configure " + Room.ListRoomPlayer[SelectedPlayerIndex].Name, FirstPlayerChoiceIndex + 2);
            if (FirstPlayerChoiceIndex > 0)
            {
                SeatQuestion.ListChoice.Add("Select AI");
                SeatQuestion.ListChoice.Add("Story Character");
            }

            SeatQuestion.ListChoice.Add("Select Character");
            SeatQuestion.ListChoice.Add("Edit Book");
            SeatQuestion.ListChoice.Add("Return");
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SeatQuestion.Update();
            if (SeatQuestion.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            RemoveFromPanelList(this);

            Player SeatPlayer = (Player)Room.ListRoomPlayer[SelectedPlayerIndex];
            int FirstPlayerChoiceIndex = GetFirstPlayerChoiceIndex();
            if (SeatQuestion.ChosenIndex < FirstPlayerChoiceIndex)
            {
                Player AIOwner = (Player)PlayerManager.ListLocalPlayer[0];
                if (SeatQuestion.ChosenIndex == 0)
                {
                    Owner.PushScreen(new SelectSeatAIScreen(CardSymbols.Symbols, IconHolder.Icons, AIOwner, SeatPlayer));
                }
                else
                {
                    Owner.PushScreen(new SelectSeatStoryCharacterScreen(AIOwner, SeatPlayer));
                }
            }
            else if (SeatQuestion.ChosenIndex == FirstPlayerChoiceIndex)
            {
                Owner.PushScreen(new CharacterSelectionScreen(CardSymbols.Symbols, SeatPlayer, false));
            }
            else if (SeatQuestion.ChosenIndex == FirstPlayerChoiceIndex + 1)
            {
                Owner.PushScreen(new ChooseBookScreen(CardSymbols.Symbols, IconHolder.Icons, SeatPlayer));
            }
        }

        private int GetFirstPlayerChoiceIndex()
        {
            if (SelectedPlayerIndex < Room.ListRoomBot.Count && Room.ListRoomPlayer[SelectedPlayerIndex] == Room.ListRoomBot[SelectedPlayerIndex])
            {
                return BotChoiceCount;
            }

            return 0;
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
            return new GamePreparationConfigurePlayerPopup(ListActionMenuChoice, SeatQuestion, Room, SelectedPlayerIndex, Owner);
        }

        protected override void OnCancelPanel()
        {
        }
    }
}
