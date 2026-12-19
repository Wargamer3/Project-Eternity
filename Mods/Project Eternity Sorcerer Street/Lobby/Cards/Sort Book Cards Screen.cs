using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SortBookCardsScreen : GameScreen
    {
        private const int SortOrderCount = 5;
        private const int ReturnChoice = 10;

        private readonly CardBook SortedBook;
        private readonly GameScreen CoveredScreen;

        private LobbyQuestionBox QuestionBox;

        public SortBookCardsScreen(CardBook SortedBook, GameScreen CoveredScreen)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.SortedBook = SortedBook;
            this.CoveredScreen = CoveredScreen;
        }

        public override void Load()
        {
            SpriteFont fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            QuestionBox.Ask("Card sorting\nArrange by:", ReturnChoice);
            QuestionBox.ListChoice.Add("Per-Type Name Order");
            QuestionBox.ListChoice.Add("ST Order");
            QuestionBox.ListChoice.Add("MHP Order");
            QuestionBox.ListChoice.Add("Cost Order");
            QuestionBox.ListChoice.Add("Rarity Order");
            QuestionBox.ListChoice.Add("Per-Type Name Reverse Order");
            QuestionBox.ListChoice.Add("ST Reverse Order");
            QuestionBox.ListChoice.Add("MHP Reverse Order");
            QuestionBox.ListChoice.Add("Cost Reverse Order");
            QuestionBox.ListChoice.Add("Rarity Reverse Order");
            QuestionBox.ListChoice.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            QuestionBox.Update();
            if (QuestionBox.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            if (QuestionBox.ChosenIndex != ReturnChoice)
            {
                BookCardComparer.SortOrders SortOrder = (BookCardComparer.SortOrders)(QuestionBox.ChosenIndex % SortOrderCount);
                SortedBook.ListCard.Sort(new BookCardComparer(SortOrder, QuestionBox.ChosenIndex >= SortOrderCount));
            }

            RemoveScreen(this);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            CoveredScreen.Draw(g);
            QuestionBox.Draw(g);
        }
    }
}
