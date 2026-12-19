using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ResetBookScreen : GameScreen
    {
        private enum ResetSteps { Refused, Asking, Done }

        private const int YesChoice = 0;
        private const int NoChoice = 1;

        private readonly Player ActivePlayer;
        private readonly CardBook BookToReset;
        private readonly EditBookScreen BookMenu;

        private LobbyQuestionBox QuestionBox;
        private ResetSteps ResetStep;

        public ResetBookScreen(Player ActivePlayer, CardBook BookToReset, EditBookScreen BookMenu)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.ActivePlayer = ActivePlayer;
            this.BookToReset = BookToReset;
            this.BookMenu = BookMenu;
        }

        public override void Load()
        {
            SpriteFont fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);

            if (BookToReset == ActivePlayer.Inventory.ActiveBook)
            {
                QuestionBox.Ask("Cannot reset to default\nthe book you are using", 0);
                QuestionBox.ListChoice.Add("Return");
                ResetStep = ResetSteps.Refused;
            }
            else if (ActivePlayer.Inventory.DicOwnedBook.Count == 1)
            {
                QuestionBox.Ask("Cannot reset because it would eliminate\nthe last remaining standard book", 0);
                QuestionBox.ListChoice.Add("Return");
                ResetStep = ResetSteps.Refused;
            }
            else
            {
                QuestionBox.Ask("Reset \"" + BookToReset.BookName + "\"\nto its initial state?\nThe book will be removed from your books.", NoChoice);
                QuestionBox.ListChoice.Add("Yes");
                QuestionBox.ListChoice.Add("No");
                ResetStep = ResetSteps.Asking;
            }
        }

        public override void Update(GameTime gameTime)
        {
            QuestionBox.Update();
            if (QuestionBox.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            switch (ResetStep)
            {
                case ResetSteps.Refused:
                    RemoveScreen(this);
                    break;

                case ResetSteps.Asking:
                    if (QuestionBox.ChosenIndex == YesChoice)
                    {
                        ActivePlayer.Inventory.RemoveBook(BookToReset);
                        ActivePlayer.SaveLocally();
                        QuestionBox.Ask("Book reset", 0);
                        QuestionBox.ListChoice.Add("Return");
                        ResetStep = ResetSteps.Done;
                    }
                    else
                    {
                        RemoveScreen(this);
                    }
                    break;

                case ResetSteps.Done:
                    RemoveScreen(this);
                    RemoveScreen(BookMenu);
                    break;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            BookMenu.Draw(g);
            QuestionBox.Draw(g);
        }
    }
}
