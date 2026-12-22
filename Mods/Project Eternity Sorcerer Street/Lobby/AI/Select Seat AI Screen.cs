using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SelectSeatAIScreen : GameScreen
    {
        #region Ressources

        private CardSymbols Symbols;
        private IconHolder Icons;

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Player AIOwner;
        private readonly Player SeatBot;
        private readonly List<Bot> ListBot;

        private LobbyMenuList AIList;
        private bool ShowsProfile;

        public SelectSeatAIScreen(CardSymbols Symbols, IconHolder Icons, Player AIOwner, Player SeatBot)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.AIOwner = AIOwner;
            this.SeatBot = SeatBot;

            ListBot = new List<Bot>();
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            AIList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            foreach (Bot OwnedBot in AIOwner.Inventory.DicOwnedBot.Values)
            {
                ListBot.Add(OwnedBot);
                AIList.ListRow.Add(OwnedBot.Name);
            }

            AIList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            AIList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (AIList.CursorIndex < ListBot.Count)
                {
                    SeatBot.UseBot(ListBot[AIList.CursorIndex]);
                }

                RemoveScreen(this);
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

        public override void BeginDraw(CustomSpriteBatch g)
        {
            SorcererStreetInventoryScreen.CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            SorcererStreetInventoryScreen.CubeBackground.Draw(g, true);

            g.DrawString(fntOxanimumBoldTitle, "AI SELECTION", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);

            AIList.Draw(g);

            if (AIList.CursorIndex < ListBot.Count)
            {
                ChooseAIScreen.DrawAIInformation(g, sprExtraFrame, fntMenuText, Symbols, Icons, ListBot[AIList.CursorIndex], ShowsProfile);
            }

            g.DrawString(fntOxanimumRegular, "Choose an AI character", new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookEditHints(g, fntMenuText, "Select", ColorText);
        }
    }
}
