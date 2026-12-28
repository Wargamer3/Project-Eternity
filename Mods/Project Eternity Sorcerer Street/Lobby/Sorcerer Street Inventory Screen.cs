using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetInventoryScreen : GameScreen
    {
        // The book information frame, measured on a screen 2160 pixels high.
        private const int BookTextX = 2790;
        private const int BookTextRight = 3550;
        private const int BookLeftColumnX = 2810;
        private const int BookRightColumnX = 3230;
        private const int BookRowHeight = 56;
        private const int BookIconHeight = 50;

        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntMenuText;
        private SpriteFont fntOxanimumRegular;

        public static CubeBackgroundSmall CubeBackground;

        private CardSymbols Symbols;
        private IconHolder Icons;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Player ActivePlayer;
        private readonly CubeBackgroundSmall PreviousCubeBackground;
        private LobbyMenuList MenuList;

        public SorcererStreetInventoryScreen(Player ActivePlayer)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.ActivePlayer = ActivePlayer;

            PreviousCubeBackground = CubeBackground;
            CubeBackground = new CubeBackgroundSmall();
        }

        public override void Load()
        {
            Symbols = CardSymbols.Symbols;
            Icons = IconHolder.Icons;

            CubeBackground.Load(Content);

            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            MenuList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            MenuList.ListRow.Add("Book Edit");
            MenuList.ListRow.Add("Change Book");
            MenuList.ListRow.Add("Raise Creature");
            MenuList.ListRow.Add("AI Edit");
            MenuList.ListRow.Add("Character Selection");
            MenuList.ListRow.Add("Maintenance");
            MenuList.ListRow.Add("Battle Tester");
            MenuList.ListRow.Add("Save");
            MenuList.ListRow.Add("Cutscene Preview");
            MenuList.ListRow.Add("Return");
        }

        public override void Unload()
        {
            CubeBackground.Unload();
            CubeBackground = PreviousCubeBackground;
        }

        public override void Update(GameTime gameTime)
        {
            MenuHelper.UpdateAnimationTimer(gameTime);

            MenuList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                switch (MenuList.CursorIndex)
                {
                    case 0:
                        PushScreen(new ChooseBookScreen(Symbols, Icons, ActivePlayer));
                        break;

                    case 1:
                        PushScreen(new ChangeBookScreen(Symbols, Icons, ActivePlayer));
                        break;

                    case 2:
                        PushScreen(new ChooseRaisedCreatureScreen(Symbols, ActivePlayer));
                        break;

                    case 3:
                        PushScreen(new ChooseAIScreen(Symbols, Icons, ActivePlayer));
                        break;

                    case 4:
                        PushScreen(new CharacterSelectionScreen(Symbols, ActivePlayer, true));
                        break;

                    case 5:
                        break;

                    case 6:
                        PushScreen(new BattleTesterScreen(ActivePlayer));
                        break;

                    case 7:
                        ActivePlayer.SaveLocally();
                        break;

                    case 8:
                        PushScreen(new SorcererStreetCinematics(ActivePlayer));
                        break;

                    case 9:
                        RemoveScreen(this);
                        break;
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            CubeBackground.Draw(g, true);

            g.DrawString(fntOxanimumBoldTitle, "INVENTORY", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);

            MenuList.Draw(g);

            DrawBookInformation(g, sprExtraFrame, fntMenuText, "Player Information", Symbols, Icons, ActivePlayer.Inventory.GlobalBook);

            g.DrawString(fntOxanimumRegular, GetChoiceHelp(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            DrawConfirmCancelHints(g, fntMenuText, "Confirm", "Return", ColorText);
        }

        private string GetChoiceHelp()
        {
            switch (MenuList.CursorIndex)
            {
                case 0:
                    return "Create or edit a book";

                case 1:
                    return "Choose the book to play with";

                case 2:
                    return "Make your own creatures stronger";

                case 3:
                    return "Create or edit an AI character";

                case 4:
                    return "Choose the character to play with";

                case 5:
                    return "Open the maintenance menu";

                case 6:
                    return "Simulate a battle between two creatures";

                case 7:
                    return "Save this player";

                case 8:
                    return "Watch the cutscenes";

                default:
                    return "Return to the previous screen";
            }
        }

        public static void DrawBookEditHints(CustomSpriteBatch g, SpriteFont HintFont, string ConfirmText, Color ColorText)
        {
            float HintX = DrawConfirmCancelHints(g, HintFont, ConfirmText, "Return", ColorText);
            DrawNextHint(g, HintFont, MenuHelper.ButtonHints.Option, "Toggle Info", HintX, ColorText);
        }

        public static float DrawConfirmCancelHints(CustomSpriteBatch g, SpriteFont HintFont, string ConfirmText, string CancelText, Color ColorText)
        {
            float Ratio = Constants.Height / 2160f;
            float HintX = MenuHelper.DrawButtonHintRightAligned(g, HintFont, MenuHelper.ButtonHints.Cancel, CancelText, Constants.Width - 212 * Ratio, (int)(2018 * Ratio), ColorText);
            return DrawNextHint(g, HintFont, MenuHelper.ButtonHints.Confirm, ConfirmText, HintX, ColorText);
        }

        public static float DrawNextHint(CustomSpriteBatch g, SpriteFont HintFont, MenuHelper.ButtonHints ButtonHint, string HintText, float PreviousHintX, Color ColorText)
        {
            float Ratio = Constants.Height / 2160f;
            return MenuHelper.DrawButtonHintRightAligned(g, HintFont, ButtonHint, HintText, PreviousHintX - 30 * Ratio, (int)(2018 * Ratio), ColorText);
        }

        public static void DrawBookIsReady(CustomSpriteBatch g, SpriteFont ActiveFont, string PlayerName, CardBook ActiveBook)
        {
            Color ColorBox = Color.FromNonPremultiplied(204, 204, 204, 255);
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            float Ratio = Constants.Height / 2160f;

            int DrawX = Constants.Width - Constants.Width / 8;
            int DrawY = (int)(80 * Ratio);
            g.DrawStringMiddleAligned(ActiveFont, PlayerName + "/" + ActiveBook.BookName, new Vector2(Constants.Width / 2, DrawY), ColorText);
            g.DrawStringRightAligned(ActiveFont, ActiveBook.TotalCards + " card(s)", new Vector2(DrawX, DrawY), ColorText);
            if (ActiveBook.TotalCards < CardBook.PlayableCardCount)
            {
                g.DrawString(ActiveFont, "Too few", new Vector2(DrawX + 20, DrawY), ColorText);
            }
            else if (ActiveBook.TotalCards > CardBook.PlayableCardCount)
            {
                g.DrawString(ActiveFont, "Over", new Vector2(DrawX + 20, DrawY), ColorText);
            }
            else
            {
                g.DrawString(ActiveFont, "OK", new Vector2(DrawX + 20, DrawY), ColorText);
            }
        }

        public static void DrawCardInformation(CustomSpriteBatch g, CardSymbols Symbols, SpriteFont fntCardInfo, Player ActivePlayer, Card ShownCard)
        {
            float Ratio = Constants.Height / 2160f;
            ShownCard.DrawCardInfo(g, Symbols, fntCardInfo, ActivePlayer, 236 * Ratio, 356 * Ratio);
        }

        public static void DrawBookInformation(CustomSpriteBatch g, Texture2D sprExtraFrame, SpriteFont ActiveFont, string Title, CardSymbols Symbols, IconHolder Icons, CardBook ActiveBook)
        {
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            float Ratio = Constants.Height / 2160f;

            DrawInformationFrame(g, sprExtraFrame, ActiveFont, Title);
            DrawBookUpdate(g, ActiveFont, ActiveBook);
            g.DrawString(ActiveFont, "Wins / Games", new Vector2(BookTextX, 508) * Ratio, ColorText);
            g.DrawStringRightAligned(ActiveFont, ActiveBook.Wins + "/" + ActiveBook.GamesPlayed, new Vector2(BookTextRight, 508) * Ratio, ColorText);
            DrawBookLine(g, 564);
            g.DrawString(ActiveFont, "Type / Card Count", new Vector2(BookTextX, 566) * Ratio, ColorText);
            DrawBookCardCounts(g, ActiveFont, Symbols, ActiveBook, 622);
        }

        public static void DrawInformationFrame(CustomSpriteBatch g, Texture2D sprExtraFrame, SpriteFont ActiveFont, string Title)
        {
            float Ratio = Constants.Height / 2160f;
            g.Draw(sprExtraFrame, new Vector2(2750, 400) * Ratio, null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);
            g.DrawString(ActiveFont, Title, new Vector2(2770, 400) * Ratio, Color.FromNonPremultiplied(65, 70, 65, 255));
        }

        private static void DrawBookUpdate(CustomSpriteBatch g, SpriteFont ActiveFont, CardBook ActiveBook)
        {
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            float Ratio = Constants.Height / 2160f;
            g.DrawString(ActiveFont, "Updated", new Vector2(BookTextX, 460) * Ratio, ColorText);
            g.DrawStringRightAligned(ActiveFont, $"{ActiveBook.LastModification:dd/MM/yyyy HH:mm}", new Vector2(BookTextRight, 460) * Ratio, ColorText);
        }

        private static void DrawBookLine(CustomSpriteBatch g, float LineY)
        {
            float Ratio = Constants.Height / 2160f;
            g.DrawLine(sprPixel, new Vector2(BookTextX, LineY) * Ratio, new Vector2(BookTextRight, LineY) * Ratio, Color.FromNonPremultiplied(65, 70, 65, 255));
        }

        private static void DrawBookCardCounts(CustomSpriteBatch g, SpriteFont ActiveFont, CardSymbols Symbols, CardBook ActiveBook, float FirstRowY)
        {
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            float Ratio = Constants.Height / 2160f;
            float RowY = FirstRowY;

            DrawBookCount(g, ActiveFont, Symbols.sprElementNeutral, ActiveBook.UniqueCreaturesNeutral, ActiveBook.TotalCreaturesNeutral, BookLeftColumnX, RowY);
            DrawBookCount(g, ActiveFont, Symbols.sprElementFire, ActiveBook.UniqueCreaturesFire, ActiveBook.TotalCreaturesFire, BookRightColumnX, RowY);
            RowY += BookRowHeight;
            DrawBookCount(g, ActiveFont, Symbols.sprElementWater, ActiveBook.UniqueCreaturesWater, ActiveBook.TotalCreaturesWater, BookLeftColumnX, RowY);
            DrawBookCount(g, ActiveFont, Symbols.sprElementEarth, ActiveBook.UniqueCreaturesEarth, ActiveBook.TotalCreaturesEarth, BookRightColumnX, RowY);
            RowY += BookRowHeight;
            DrawBookCount(g, ActiveFont, Symbols.sprElementAir, ActiveBook.UniqueCreaturesAir, ActiveBook.TotalCreaturesAir, BookLeftColumnX, RowY);
            DrawBookCount(g, ActiveFont, Symbols.sprElementMulti, ActiveBook.UniqueCreaturesMulti, ActiveBook.TotalCreaturesMulti, BookRightColumnX, RowY);
            RowY += BookRowHeight;
            DrawBookCount(g, ActiveFont, Symbols.sprItemsWeapon, ActiveBook.UniqueItemsWeapon, ActiveBook.TotalItemsWeapon, BookLeftColumnX, RowY);
            DrawBookCount(g, ActiveFont, Symbols.sprItemsArmor, ActiveBook.UniqueItemsArmor, ActiveBook.TotalItemsArmor, BookRightColumnX, RowY);
            RowY += BookRowHeight;
            DrawBookCount(g, ActiveFont, Symbols.sprItemsTool, ActiveBook.UniqueItemsTool, ActiveBook.TotalItemsTool, BookLeftColumnX, RowY);
            DrawBookCount(g, ActiveFont, Symbols.sprItemsScroll, ActiveBook.UniqueItemsScroll, ActiveBook.TotalItemsScroll, BookRightColumnX, RowY);
            RowY += BookRowHeight;
            DrawBookCount(g, ActiveFont, Symbols.sprSpellsSingle, ActiveBook.UniqueSpellsSingle, ActiveBook.TotalSpellsSingle, BookLeftColumnX, RowY);
            DrawBookCount(g, ActiveFont, Symbols.sprSpellsMultiple, ActiveBook.UniqueSpellsMultiple, ActiveBook.TotalSpellsMultiple, BookRightColumnX, RowY);
            RowY += BookRowHeight;
            DrawBookCount(g, ActiveFont, Symbols.sprEnchantSingle, ActiveBook.UniqueEnchantSingle, ActiveBook.TotalEnchantSingle, BookLeftColumnX, RowY);
            DrawBookCount(g, ActiveFont, Symbols.sprEnchantMultiple, ActiveBook.UniqueEnchantMultiple, ActiveBook.TotalEnchantMultiple, BookRightColumnX, RowY);
            RowY += BookRowHeight;

            g.DrawString(ActiveFont, "Total", new Vector2(BookRightColumnX, RowY) * Ratio, ColorText);
            DrawBookCountText(g, ActiveFont, ActiveBook.ListCard.Count, ActiveBook.TotalCards, BookRightColumnX, RowY);
            RowY += 54;
            DrawBookLine(g, RowY);
            RowY += 6;

            DrawBookShare(g, ActiveFont, Symbols.sprCreature, ActiveBook.GetCreatureCardCount(), ActiveBook.TotalCards, BookLeftColumnX, RowY);
            DrawBookShare(g, ActiveFont, Symbols.sprItemsWeapon, ActiveBook.GetItemCardCount(), ActiveBook.TotalCards, BookLeftColumnX + 260, RowY);
            DrawBookShare(g, ActiveFont, Symbols.sprSpellsSingle, ActiveBook.GetSpellCardCount(), ActiveBook.TotalCards, BookLeftColumnX + 520, RowY);
        }

        private static void DrawBookCount(CustomSpriteBatch g, SpriteFont ActiveFont, Texture2D sprIcon, int UniqueCount, int TotalCount, float ColumnX, float RowY)
        {
            DrawBookIcon(g, sprIcon, ColumnX, RowY);
            DrawBookCountText(g, ActiveFont, UniqueCount, TotalCount, ColumnX, RowY);
        }

        private static void DrawBookCountText(CustomSpriteBatch g, SpriteFont ActiveFont, int UniqueCount, int TotalCount, float ColumnX, float TextY)
        {
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            float Ratio = Constants.Height / 2160f;
            g.DrawStringRightAligned(ActiveFont, UniqueCount + "/", new Vector2(ColumnX + 200, TextY) * Ratio, ColorText);
            g.DrawStringRightAligned(ActiveFont, TotalCount.ToString(), new Vector2(ColumnX + 280, TextY) * Ratio, ColorText);
        }

        private static void DrawBookShare(CustomSpriteBatch g, SpriteFont ActiveFont, Texture2D sprIcon, int TypeCount, int TotalCards, float X, float RowY)
        {
            float Ratio = Constants.Height / 2160f;
            DrawBookIcon(g, sprIcon, X, RowY);
            g.DrawString(ActiveFont, GetBookShare(TypeCount, TotalCards) + "%", new Vector2(X + 70, RowY) * Ratio, Color.FromNonPremultiplied(65, 70, 65, 255));
        }

        private static void DrawBookIcon(CustomSpriteBatch g, Texture2D sprIcon, float X, float RowY)
        {
            float Ratio = Constants.Height / 2160f;
            float IconScale = BookIconHeight * Ratio / sprIcon.Height;
            g.Draw(sprIcon, new Vector2(X, RowY) * Ratio, null, Color.White, 0f, Vector2.Zero, IconScale, SpriteEffects.None, 0f);
        }

        private static int GetBookShare(int TypeCount, int TotalCards)
        {
            if (TotalCards == 0)
            {
                return 0;
            }

            return TypeCount * 100 / TotalCards;
        }

        public static void DrawBookProfile(CustomSpriteBatch g, Texture2D sprExtraFrame, SpriteFont ActiveFont, string Title, CardBook ActiveBook)
        {
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            float Ratio = Constants.Height / 2160f;

            DrawInformationFrame(g, sprExtraFrame, ActiveFont, Title);
            DrawBookUpdate(g, ActiveFont, ActiveBook);
            DrawBookLine(g, 556);
            g.DrawString(ActiveFont, FitTextToWidth(ActiveFont, ActiveBook.Profile, (BookTextRight - BookTextX) * Ratio), new Vector2(BookTextX, 586) * Ratio, ColorText);
        }

        public static void DrawBookInformationSmall(CustomSpriteBatch g, Texture2D sprExtraFrame, SpriteFont ActiveFont, string Title, CardSymbols Symbols, IconHolder Icons, CardBook ActiveBook)
        {
            float Ratio = Constants.Height / 2160f;

            DrawInformationFrame(g, sprExtraFrame, ActiveFont, Title);
            DrawBookCardCounts(g, ActiveFont, Symbols, ActiveBook, 470);
            DrawBookIcon(g, Icons.sprOption, BookLeftColumnX, 1100);
            g.DrawString(ActiveFont, "Information Display On/Off", new Vector2(BookLeftColumnX + 70, 1100) * Ratio, Color.FromNonPremultiplied(65, 70, 65, 255));
        }
    }
}
