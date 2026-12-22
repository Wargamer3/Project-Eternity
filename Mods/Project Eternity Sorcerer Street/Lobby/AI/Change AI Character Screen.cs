using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ChangeAICharacterScreen : GameScreen
    {
        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Player ActivePlayer;
        private readonly Bot EditedBot;
        private readonly List<PlayerCharacter> ListCharacter;

        private LobbyMenuList CharacterList;

        public ChangeAICharacterScreen(Player ActivePlayer, Bot EditedBot)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.ActivePlayer = ActivePlayer;
            this.EditedBot = EditedBot;

            ListCharacter = new List<PlayerCharacter>();
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            CharacterList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            int SelectedRow = 0;
            foreach (PlayerCharacterInfo OwnedCharacter in ActivePlayer.Inventory.DicOwnedCharacter.Values)
            {
                if (OwnedCharacter.Character.CharacterPath == EditedBot.Character.CharacterPath)
                {
                    SelectedRow = ListCharacter.Count;
                }

                ListCharacter.Add(OwnedCharacter.Character);
                CharacterList.ListRow.Add(OwnedCharacter.Character.Name);
            }

            CharacterList.ListRow.Add("Return");
            CharacterList.SelectRow(SelectedRow);
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            CharacterList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (CharacterList.CursorIndex < ListCharacter.Count)
                {
                    EditedBot.ChangeCharacter(ListCharacter[CharacterList.CursorIndex]);
                }

                RemoveScreen(this);
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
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
            g.DrawStringMiddleAligned(fntMenuText, EditedBot.Name + "/Change Avatar", new Vector2(Constants.Width / 2, (int)(80 * Ratio)), ColorText);

            CharacterList.Draw(g);

            if (CharacterList.CursorIndex < ListCharacter.Count)
            {
                DrawCharacterInformation(g, ListCharacter[CharacterList.CursorIndex]);
            }

            g.DrawString(fntOxanimumRegular, "Choose this AI's avatar", new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Select", "Return", ColorText);
        }

        private void DrawCharacterInformation(CustomSpriteBatch g, PlayerCharacter ShownCharacter)
        {
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            float Ratio = Constants.Height / 2160f;

            int OffsetX = (int)(2750 * Ratio);
            int OffsetY = (int)(400 * Ratio);
            int InformationWidth = (int)(792 * Ratio);

            g.Draw(sprExtraFrame, new Vector2(OffsetX, OffsetY), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);

            int DrawX = OffsetX;
            int DrawY = OffsetY + (int)(50 * Ratio);
            g.DrawString(fntMenuText, "Avatar", new Vector2(DrawX + 10, DrawY - 20), ColorText);
            DrawY += (int)(20 * Ratio);
            g.DrawString(fntMenuText, ShownCharacter.Name, new Vector2(DrawX + 15, DrawY), ColorText);
            DrawX = OffsetX + (int)(82 * Ratio);
            DrawY += (int)(80 * Ratio);
            g.DrawLine(sprPixel, new Vector2(DrawX + 10, DrawY), new Vector2(DrawX + InformationWidth - 20, DrawY), ColorText);
            DrawY += (int)(30 * Ratio);
            float TextX = DrawX + 25;
            float TextWidth = OffsetX + 800 * Ratio - TextX;
            g.DrawString(fntMenuText, FitTextToWidth(fntMenuText, ShownCharacter.Description, TextWidth), new Vector2(TextX, DrawY), ColorText);
        }
    }
}
