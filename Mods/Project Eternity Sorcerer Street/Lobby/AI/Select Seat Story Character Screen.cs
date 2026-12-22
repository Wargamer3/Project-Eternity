using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SelectSeatStoryCharacterScreen : GameScreen
    {
        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Player AIOwner;
        private readonly Player SeatBot;

        private List<StoryCharacter> ListStoryCharacter;
        private LobbyMenuList CharacterList;

        public SelectSeatStoryCharacterScreen(Player AIOwner, Player SeatBot)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.AIOwner = AIOwner;
            this.SeatBot = SeatBot;
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            ListStoryCharacter = StoryCharacter.LoadAvailableCharacters(AIOwner);
            CharacterList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            foreach (StoryCharacter AvailableCharacter in ListStoryCharacter)
            {
                CharacterList.ListRow.Add(AvailableCharacter.Character.Name);
            }

            CharacterList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            CharacterList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (CharacterList.CursorIndex < ListStoryCharacter.Count)
                {
                    SeatBot.UseBot(ListStoryCharacter[CharacterList.CursorIndex].CreateRandomAIBot());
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

            g.DrawString(fntOxanimumBoldTitle, "STORY CHARACTER", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);

            CharacterList.Draw(g);

            if (CharacterList.CursorIndex < ListStoryCharacter.Count)
            {
                DrawCharacterInformation(g, ListStoryCharacter[CharacterList.CursorIndex].Character, ColorText);
            }

            g.DrawString(fntOxanimumRegular, "Select the character for the match", new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Select", "Return", ColorText);
        }

        private void DrawCharacterInformation(CustomSpriteBatch g, PlayerCharacter ShownCharacter, Color ColorText)
        {
            float Ratio = Constants.Height / 2160f;
            Vector2 FramePosition = new Vector2((int)(2750 * Ratio), (int)(400 * Ratio));
            float FrameCenterX = FramePosition.X + sprExtraFrame.Width * Ratio / 2;

            g.Draw(sprExtraFrame, FramePosition, null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0.9f);
            g.DrawStringCentered(fntOxanimumRegular, ShownCharacter.Name, new Vector2(FrameCenterX, FramePosition.Y + 130 * Ratio), ColorText);

            Texture2D sprPortrait = ShownCharacter.SpriteShop;
            float PortraitScale = 600 * Ratio / sprPortrait.Width;
            g.Draw(sprPortrait, new Vector2(FrameCenterX, FramePosition.Y + 240 * Ratio), null, Color.White, 0f, new Vector2(sprPortrait.Width / 2, 0), PortraitScale, SpriteEffects.None, 0f);
        }
    }
}
