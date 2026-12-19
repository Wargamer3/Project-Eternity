using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CopyAIBookToNormalScreen : GameScreen
    {
        private readonly Player ActivePlayer;
        private readonly CardBook SourceBook;
        private readonly GameScreen CoveredScreen;

        private LobbyQuestionBox QuestionBox;
        private LobbyNamePrompt NamePrompt;

        public CopyAIBookToNormalScreen(Player ActivePlayer, CardBook SourceBook, GameScreen CoveredScreen)
        {
            RequireFocus = true;
            RequireDrawFocus = false;
            this.ActivePlayer = ActivePlayer;
            this.SourceBook = SourceBook;
            this.CoveredScreen = CoveredScreen;
        }

        public override void Load()
        {
            SpriteFont fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);

            if (!OwnsEveryCard())
            {
                QuestionBox.Ask("You don't own every card\nin this book.", 0);
                QuestionBox.ListChoice.Add("Return");
                return;
            }

            string DefaultName = SourceBook.BookName;
            if (ActivePlayer.Inventory.DicOwnedBook.ContainsKey(DefaultName))
            {
                DefaultName = ActivePlayer.Inventory.GetUnusedBookName(SourceBook.BookName, 2);
            }

            NamePrompt = new LobbyNamePrompt(CreateBookScreen.BookNameKeyboardTitle, "Enter a name for this copied book.", CreateBookScreen.BookNameConfirmationText, ActivePlayer.Inventory.GetUsedBookNames(null), DefaultName, QuestionBox);
        }

        private bool OwnsEveryCard()
        {
            Dictionary<string, Dictionary<string, CardInfo>> DicOwnedCardByType = ActivePlayer.Inventory.GlobalBook.DicCardsByType;
            foreach (CardInfo BookCard in SourceBook.ListCard)
            {
                Dictionary<string, CardInfo> DicOwnedCardByPath;
                if (!DicOwnedCardByType.TryGetValue(BookCard.Card.CardType, out DicOwnedCardByPath) || !DicOwnedCardByPath.ContainsKey(BookCard.Card.Path))
                {
                    return false;
                }
            }

            return true;
        }

        public override void Update(GameTime gameTime)
        {
            if (NamePrompt == null)
            {
                QuestionBox.Update();
                if (QuestionBox.ChosenIndex != LobbyQuestionBox.NothingChosen)
                {
                    RemoveScreen(this);
                }

                return;
            }

            NamePrompt.Update();

            if (NamePrompt.IsFinished())
            {
                ActivePlayer.Inventory.AddBook(new CardBook(SourceBook, NamePrompt.ChosenName, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget));
                ActivePlayer.SaveLocally();
                RemoveScreen(this);
            }
            else if (NamePrompt.IsCancelled())
            {
                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            CoveredScreen.Draw(g);
            if (NamePrompt == null)
            {
                QuestionBox.Draw(g);
            }
            else
            {
                NamePrompt.Draw(g);
            }
        }
    }
}
