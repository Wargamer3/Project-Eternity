using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class EditAIBookScreen : GameScreen
    {
        private enum MenuChoices { Edit, Use, EditProfile, ChangeBookCover, CopyToNormalBook, NameChange, Reset, Return }

        #region Ressources

        private CardSymbols Symbols;
        private IconHolder Icons;

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Player ActivePlayer;
        private readonly Bot EditedBot;
        private readonly CardBook EditedBook;

        private LobbyMenuList MenuList;
        private bool ShowsProfile;

        public EditAIBookScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, Bot EditedBot, CardBook EditedBook)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
            this.EditedBot = EditedBot;
            this.EditedBook = EditedBook;
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            MenuList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            MenuList.ListRow.Add("Edit");
            MenuList.ListRow.Add("Use This Book");
            MenuList.ListRow.Add("Edit Profile");
            MenuList.ListRow.Add("Change Book Cover");
            MenuList.ListRow.Add("Copy to Normal Book");
            MenuList.ListRow.Add("Name Change");
            MenuList.ListRow.Add("Reset");
            MenuList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            MenuList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                switch ((MenuChoices)MenuList.CursorIndex)
                {
                    case MenuChoices.Edit:
                        PushScreen(new EditBookCardListScreen(Symbols, Icons, ActivePlayer, EditedBook));
                        break;

                    case MenuChoices.Use:
                        EditedBot.ActiveBook = EditedBook;
                        break;

                    case MenuChoices.EditProfile:
                        PushScreen(new EditBookProfileScreen(ActivePlayer, EditedBook, this));
                        break;

                    case MenuChoices.ChangeBookCover:
                        PushScreen(new ChooseBookCoverScreen(EditedBook, ActivePlayer));
                        break;

                    case MenuChoices.CopyToNormalBook:
                        PushScreen(new CopyAIBookToNormalScreen(ActivePlayer, EditedBook, this));
                        break;

                    case MenuChoices.NameChange:
                        PushScreen(new RenameAIBookScreen(EditedBot, EditedBook, this));
                        break;

                    case MenuChoices.Reset:
                        PushScreen(new ResetAIBookScreen(EditedBot, EditedBook, this));
                        break;

                    case MenuChoices.Return:
                        RemoveScreen(this);
                        break;
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
            else if (InputHelper.InputRButtonPressed())
            {
                ShowsProfile = !ShowsProfile;
            }
        }

        private string GetChoiceHelp()
        {
            switch ((MenuChoices)MenuList.CursorIndex)
            {
                case MenuChoices.Edit:
                    return "Edit this AI's book";

                case MenuChoices.Use:
                    return "Make this AI use this book";

                case MenuChoices.EditProfile:
                    return "Change this book's profile";

                case MenuChoices.ChangeBookCover:
                    return "Change your book cover";

                case MenuChoices.CopyToNormalBook:
                    return "Copy this AI's book as a normal book";

                case MenuChoices.NameChange:
                    return "Change the AI's book name";

                case MenuChoices.Reset:
                    return "Reset this book";

                default:
                    return "Return to the AI's books";
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            SorcererStreetInventoryScreen.CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            SorcererStreetInventoryScreen.CubeBackground.Draw(g, true);

            g.DrawString(fntOxanimumBoldTitle, "AI EDIT", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, EditedBot.Name, EditedBook);

            MenuList.Draw(g);

            if (ShowsProfile)
            {
                SorcererStreetInventoryScreen.DrawBookProfile(g, sprExtraFrame, fntMenuText, "Book Information", EditedBook);
            }
            else
            {
                SorcererStreetInventoryScreen.DrawBookInformation(g, sprExtraFrame, fntMenuText, "Book Information", Symbols, Icons, EditedBook);
            }

            g.DrawString(fntOxanimumRegular, GetChoiceHelp(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookEditHints(g, fntMenuText, "Select", ColorText);
        }
    }
}
