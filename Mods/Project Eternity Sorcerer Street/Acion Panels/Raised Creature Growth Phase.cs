using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Shows the raised creatures that are one year older after a match played with them in the book.
    /// </summary>
    public class ActionPanelRaisedCreatureGrowthPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "RaisedCreatureGrowthPhase";
        private const int PictureY = 130;
        private const int PictureHeight = 320;
        private const int CreatureSpacing = 420;
        private const int TextY = 474;
        private const int TextBoxWidth = 380;
        private const int TextBoxHeight = 128;
        private const int TextMargin = 8;
        private const int TextLineHeight = 28;

        private Player RewardedPlayer;
        private readonly List<RaisedCreature> ListOlderCreature;
        private readonly VisibleCardIllustrations CardIllustrations;

        public ActionPanelRaisedCreatureGrowthPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            ListOlderCreature = new List<RaisedCreature>();
            CardIllustrations = new VisibleCardIllustrations(Map.Content);
        }

        public ActionPanelRaisedCreatureGrowthPhase(SorcererStreetMap Map, Player RewardedPlayer, List<RaisedCreature> ListOlderCreature)
            : base(PanelName, Map, false)
        {
            this.RewardedPlayer = RewardedPlayer;
            this.ListOlderCreature = ListOlderCreature;
            CardIllustrations = new VisibleCardIllustrations(Map.Content);
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                RemoveFromPanelList(this);
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            RewardedPlayer = Map.ListAllPlayer[BR.ReadInt32()];
            ListOlderCreature.Clear();
            int OlderCreatureCount = BR.ReadInt32();
            for (int C = 0; C < OlderCreatureCount; ++C)
            {
                ListOlderCreature.Add(RewardedPlayer.Inventory.ListRaisedCreature[BR.ReadInt32()]);
            }
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(Map.ListAllPlayer.IndexOf(RewardedPlayer));
            BW.AppendInt32(ListOlderCreature.Count);
            foreach (RaisedCreature OlderCreature in ListOlderCreature)
            {
                BW.AppendInt32(RewardedPlayer.Inventory.ListRaisedCreature.IndexOf(OlderCreature));
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelRaisedCreatureGrowthPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;

            MenuHelper.DrawInfoBand(g, (int)(36 * Ratio), (int)(62 * Ratio));
            float TopTextY = 51 * Ratio;
            g.DrawString(Map.fntMenuText, RewardedPlayer.Name, new Vector2(115 * Ratio, TopTextY), Color.White);
            g.DrawString(Map.fntMenuText, "Your creatures are 1 year older", new Vector2(265 * Ratio, TopTextY), Color.White);

            float CreatureX = Constants.Width / 2 - (ListOlderCreature.Count - 1) * CreatureSpacing * Ratio / 2;
            foreach (RaisedCreature OlderCreature in ListOlderCreature)
            {
                DrawOlderCreature(g, OlderCreature, CreatureX, Ratio);
                CreatureX += CreatureSpacing * Ratio;
            }

            MenuHelper.DrawInfoBand(g, (int)(622 * Ratio), (int)(62 * Ratio));
            float BottomTextY = 637 * Ratio;
            g.DrawString(Map.fntMenuText, "Raise them in the inventory", new Vector2(115 * Ratio, BottomTextY), Color.White);
            MenuHelper.DrawButtonHintRightAligned(g, Map.fntMenuText, MenuHelper.ButtonHints.Confirm, "End", 1165 * Ratio, BottomTextY);
        }

        private void DrawOlderCreature(CustomSpriteBatch g, RaisedCreature OlderCreature, float CreatureX, float Ratio)
        {
            Card OlderCreatureCard = RewardedPlayer.Inventory.GlobalBook.DicCardsByType[CreatureCard.CreatureCardType][OlderCreature.CardPath].Card;
            Texture2D sprPicture = CardIllustrations.LoadIllustration(OlderCreatureCard);
            float PictureScale = PictureHeight * Ratio / sprPicture.Height;
            g.Draw(sprPicture, new Vector2(CreatureX - sprPicture.Width * PictureScale / 2, PictureY * Ratio), null, Color.White, 0f, Vector2.Zero, PictureScale, SpriteEffects.None, 0f);

            MenuHelper.DrawBox(g, new Vector2(CreatureX - TextBoxWidth * Ratio / 2, TextY * Ratio), (int)(TextBoxWidth * Ratio), (int)(TextBoxHeight * Ratio));
            Vector2 LineCenter = new Vector2(CreatureX, (TextY + TextMargin + TextLineHeight / 2) * Ratio);
            Vector2 NextLine = new Vector2(0, TextLineHeight * Ratio);
            g.DrawStringCentered(Map.fntMenuText, OlderCreature.GetName(), LineCenter, SorcererStreetMap.TextColor);
            LineCenter += NextLine;
            g.DrawStringCentered(Map.fntMenuText, "Age " + (OlderCreature.Age - 1) + " > " + OlderCreature.Age, LineCenter, SorcererStreetMap.TextColor);
            LineCenter += NextLine;
            g.DrawStringCentered(Map.fntMenuText, "Skill Points " + (OlderCreature.SkillPoints - OlderCreature.Species.SkillPointsPerYear) + " > " + OlderCreature.SkillPoints, LineCenter, SorcererStreetMap.TextColor);
            LineCenter += NextLine;
            if (OlderCreature.OpensSlotAtCurrentAge())
            {
                g.DrawStringCentered(Map.fntMenuText, "A new slot is open", LineCenter, SorcererStreetMap.TextColor);
            }
        }
    }
}
