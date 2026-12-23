using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class EditAIScreen : GameScreen
    {
        private enum MenuChoices { Edit, Copy, EditProfile, NameChange, Reset, Return }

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

        private LobbyMenuList MenuList;
        private bool ShowsProfile;

        public EditAIScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, Bot EditedBot)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
            this.EditedBot = EditedBot;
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
            MenuList.ListRow.Add("Copy");
            MenuList.ListRow.Add("Edit Profile");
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
                        PushScreen(new EditAIContentsScreen(Symbols, Icons, ActivePlayer, EditedBot));
                        break;

                    case MenuChoices.Copy:
                        PushScreen(new CopyAIScreen(Symbols, Icons, ActivePlayer, EditedBot));
                        break;

                    case MenuChoices.EditProfile:
                        PushScreen(new EditAIProfileScreen(ActivePlayer, EditedBot, this));
                        break;

                    case MenuChoices.NameChange:
                        PushScreen(new RenameAIScreen(ActivePlayer, EditedBot, this));
                        break;

                    case MenuChoices.Reset:
                        PushScreen(new ResetAIScreen(ActivePlayer, EditedBot, this));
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
                    return "Edit this AI";

                case MenuChoices.Copy:
                    return "Copy this AI";

                case MenuChoices.EditProfile:
                    return "Edit this AI's profile";

                case MenuChoices.NameChange:
                    return "Change this AI's name";

                case MenuChoices.Reset:
                    return "Reset this AI";

                default:
                    return "Return to the AI list";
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
            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, EditedBot.Name, EditedBot.ActiveBook);

            MenuList.Draw(g);

            ChooseAIScreen.DrawAIInformation(g, sprExtraFrame, fntMenuText, Symbols, Icons, EditedBot, ShowsProfile);

            g.DrawString(fntOxanimumRegular, GetChoiceHelp(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookEditHints(g, fntMenuText, "Select", ColorText);
        }
    }
}
