using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A raised creature in the lobby: its picture, its age, its slots and its card.
    /// </summary>
    public class RaisedCreatureView
    {
        // Measured on a screen 2160 pixels high.
        public const int ColumnX = 1345;
        public const int ColumnWidth = 970;

        private const int PictureY = 250;
        private const int PictureHeight = 900;
        private const int StateY = 1215;
        private const int SlotY = 1330;
        private const int SlotWidth = 178;
        private const int SlotHeight = 222;
        private const int SlotStep = 198;
        private const int SlotBorder = 8;
        private const int SlotTextOffsetY = 34;

        private readonly CardSymbols Symbols;
        private readonly Player ActivePlayer;
        private readonly ContentManager Content;
        private readonly VisibleCardIllustrations CardIllustrations;
        private readonly SpriteFont fntSlot;
        private readonly SpriteFont fntCardInfo;
        private readonly SpriteFont fntState;

        private RaisedCreature ShownCreature;
        private Card ShownCard;
        private Texture2D sprEmptySlot;

        public RaisedCreatureView(ContentManager Content, CardSymbols Symbols, Player ActivePlayer)
        {
            this.Content = Content;
            this.Symbols = Symbols;
            this.ActivePlayer = ActivePlayer;
            CardIllustrations = new VisibleCardIllustrations(Content);

            fntSlot = Content.Load<SpriteFont>("Fonts/Arial15");
            fntCardInfo = Content.Load<SpriteFont>("Fonts/Arial30");
            fntState = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
        }

        public void Show(RaisedCreature ShownCreature)
        {
            Show(ShownCreature, ActivePlayer.Inventory.GlobalBook.DicCardsByType[CreatureCard.CreatureCardType][ShownCreature.CardPath].Card);
        }

        public void Show(RaisedCreature ShownCreature, Card ShownCard)
        {
            this.ShownCreature = ShownCreature;
            this.ShownCard = ShownCard;
            sprEmptySlot = Content.Load<Texture2D>(ShownCreature.Species.GetEmptySlotAssetPath());
        }

        public void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            float CenterX = (ColumnX + ColumnWidth / 2) * Ratio;

            Texture2D sprPicture = CardIllustrations.LoadIllustration(ShownCard);
            float PictureScale = PictureHeight * Ratio / sprPicture.Height;
            g.Draw(sprPicture, new Vector2(CenterX - sprPicture.Width * PictureScale / 2, PictureY * Ratio), null, Color.White, 0f, Vector2.Zero, PictureScale, SpriteEffects.None, 0.5f);

            string StateText = "Age " + ShownCreature.Age + "/" + ShownCreature.Species.MaximumAge + "   Skill Points " + ShownCreature.SkillPoints;
            g.DrawStringCentered(fntState, StateText, new Vector2(CenterX, StateY * Ratio), ColorText);

            SorcererStreetInventoryScreen.DrawCardInformation(g, Symbols, fntCardInfo, ActivePlayer, ShownCard);
        }

        public void DrawSlots(CustomSpriteBatch g, RaisingSlot SelectedSlot)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);
            for (int S = 0; S < ShownCreature.ListSlot.Count; ++S)
            {
                RaisingSlot ShownSlot = ShownCreature.ListSlot[S];
                Rectangle SlotArea = new Rectangle((int)((ColumnX + S * SlotStep) * Ratio), (int)(SlotY * Ratio), (int)(SlotWidth * Ratio), (int)(SlotHeight * Ratio));
                Vector2 SlotTextPosition = new Vector2(SlotArea.Center.X, SlotArea.Bottom + SlotTextOffsetY * Ratio);
                if (ShownSlot == SelectedSlot)
                {
                    Rectangle BorderArea = SlotArea;
                    BorderArea.Inflate((int)(SlotBorder * Ratio), (int)(SlotBorder * Ratio));
                    g.Draw(GameScreen.sprPixel, BorderArea, null, Color.FromNonPremultiplied(220, 110, 20, 255), 0f, Vector2.Zero, SpriteEffects.None, 0.6f);
                }

                if (ShownSlot.InstalledPart != null)
                {
                    g.Draw(CardIllustrations.LoadIllustration(ShownSlot.InstalledPart.Card), SlotArea, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.5f);
                }
                else
                {
                    g.Draw(sprEmptySlot, SlotArea, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.5f);
                    if (ShownCreature.Age < ShownSlot.RequiredAge)
                    {
                        g.DrawStringCentered(fntSlot, "Age " + ShownSlot.RequiredAge, new Vector2(SlotArea.Center.X, SlotArea.Center.Y), Color.White);
                    }
                }

                g.DrawStringCentered(fntSlot, ShownSlot.PartType.ToString(), SlotTextPosition, ColorText);
            }
        }

        public void DrawPart(CustomSpriteBatch g, RaisingPart ShownPart, Rectangle PartArea)
        {
            g.Draw(CardIllustrations.LoadIllustration(ShownPart.Card), PartArea, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0f);
        }
    }
}
