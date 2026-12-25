using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Turns over the hidden card that another player uses, then the card is used.
    /// </summary>
    public sealed class ActionPanelHiddenCardReveal : ActionPanelSorcererStreet
    {
        private const string PanelName = "HiddenCardReveal";
        private const double TurnSeconds = 0.5;
        private const double RevealSeconds = 2;

        private readonly ActionPanelSpellCardSelectionPhase CardSelection;
        private readonly Player SpellUser;
        private readonly Card HiddenCard;
        private double ElapsedSeconds;

        public ActionPanelHiddenCardReveal(SorcererStreetMap Map, ActionPanelSpellCardSelectionPhase CardSelection, Player SpellUser, Card HiddenCard)
            : base(PanelName, Map, false)
        {
            this.CardSelection = CardSelection;
            this.SpellUser = SpellUser;
            this.HiddenCard = HiddenCard;
        }

        public override void OnSelect()
        {
            SorcererStreetAudio.PlayMenuConfirm(Map);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            ElapsedSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (ElapsedSeconds >= RevealSeconds)
            {
                RemoveFromPanelList(this);
                CardSelection.UseRevealedCard(HiddenCard);
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelHiddenCardReveal(Map, CardSelection, SpellUser, HiddenCard);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, SpellUser);
            if (ElapsedSeconds >= TurnSeconds)
            {
                HiddenCard.DrawCard(g);
                HiddenCard.DrawCardInfo(g, Map.Symbols, Map.fntMenuText, SpellUser, 0, 0, Map);
                return;
            }

            float Ratio = Constants.Height / 720f;
            float TurnScale = MathF.Cos(MathHelper.Pi * Convert.ToSingle(ElapsedSeconds / TurnSeconds));
            int CardWidth = Convert.ToInt32(HiddenCard.sprCard.Width * Ratio);
            int CardHeight = Convert.ToInt32(HiddenCard.sprCard.Height * Ratio);
            Vector2 CardPosition = new Vector2(300, 140f / 3) * Ratio;
            Card.DrawCard(g, HiddenCard.sprCard, MenuHelper.sprCardBack, Color.White, CardPosition.X, CardPosition.Y, CardWidth, CardHeight, TurnScale, 1f, TurnScale > 0f);
        }
    }
}
