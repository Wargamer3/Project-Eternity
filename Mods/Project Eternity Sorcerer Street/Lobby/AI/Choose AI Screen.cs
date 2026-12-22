using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ChooseAIScreen : GameScreen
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

        private readonly Player ActivePlayer;
        private readonly List<Bot> ListBot;

        private LobbyMenuList AIList;
        private bool ShowsProfile;

        public ChooseAIScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;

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
            FillAIRows();
        }

        private void FillAIRows()
        {
            ListBot.Clear();
            AIList.ListRow.Clear();
            foreach (Bot OwnedBot in ActivePlayer.Inventory.DicOwnedBot.Values)
            {
                ListBot.Add(OwnedBot);
                AIList.ListRow.Add(OwnedBot.Name);
            }

            AIList.ListRow.Add("New");
            AIList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            FillAIRows();
            AIList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (AIList.CursorIndex < ListBot.Count)
                {
                    PushScreen(new EditAIScreen(Symbols, Icons, ActivePlayer, ListBot[AIList.CursorIndex]));
                }
                else if (AIList.CursorIndex == ListBot.Count)
                {
                    PushScreen(new CreateAIScreen(Symbols, Icons, ActivePlayer, this));
                }
                else
                {
                    RemoveScreen(this);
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

        public static void DrawAIInformation(CustomSpriteBatch g, Texture2D sprExtraFrame, SpriteFont ActiveFont, CardSymbols Symbols, IconHolder Icons, Bot ShownBot, bool ShowsProfile)
        {
            if (ShowsProfile)
            {
                DrawAIProfile(g, sprExtraFrame, ActiveFont, ShownBot);
            }
            else
            {
                SorcererStreetInventoryScreen.DrawBookInformation(g, sprExtraFrame, ActiveFont, "Book used: " + ShownBot.ActiveBook.BookName, Symbols, Icons, ShownBot.ActiveBook);
            }
        }

        public static void DrawAIProfile(CustomSpriteBatch g, Texture2D sprExtraFrame, SpriteFont ActiveFont, Bot ShownBot)
        {
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            float Ratio = Constants.Height / 2160f;

            int OffsetX = (int)(2750 * Ratio);
            int OffsetY = (int)(400 * Ratio);
            int InformationWidth = (int)(792 * Ratio);

            g.Draw(sprExtraFrame, new Vector2(OffsetX, OffsetY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);

            int DrawX = OffsetX;
            int DrawY = OffsetY + (int)(50 * Ratio);
            g.DrawString(ActiveFont, "AI Information", new Vector2(DrawX + 10, DrawY - 20), ColorText);
            DrawY += (int)(20 * Ratio);
            g.DrawString(ActiveFont, "Avatar: " + ShownBot.Character.Name, new Vector2(DrawX + 15, DrawY), ColorText);
            DrawY += (int)(60 * Ratio);
            g.DrawString(ActiveFont, "Books: " + ShownBot.DicOwnedBook.Count, new Vector2(DrawX + 15, DrawY), ColorText);
            DrawX = OffsetX + (int)(82 * Ratio);
            DrawY += (int)(80 * Ratio);
            g.DrawLine(sprPixel, new Vector2(DrawX + 10, DrawY), new Vector2(DrawX + InformationWidth - 20, DrawY), ColorText);
            DrawY += (int)(30 * Ratio);
            float ProfileX = DrawX + 25;
            float ProfileWidth = OffsetX + 800 * Ratio - ProfileX;
            g.DrawString(ActiveFont, FitTextToWidth(ActiveFont, ShownBot.Profile, ProfileWidth), new Vector2(ProfileX, DrawY), ColorText);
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

            AIList.Draw(g);

            if (AIList.CursorIndex < ListBot.Count)
            {
                DrawAIInformation(g, sprExtraFrame, fntMenuText, Symbols, Icons, ListBot[AIList.CursorIndex], ShowsProfile);
            }

            g.DrawString(fntOxanimumRegular, "Choose an AI character", new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookEditHints(g, fntMenuText, "Select", ColorText);
        }
    }
}
