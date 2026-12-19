using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelBookCoverAcquisitionPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "BookCoverAcquisitionPhase";
        private const int CoverSize = 256;

        private BookCovers.Cover AcquiredCover;
        private Texture2D sprAcquiredCover;

        public ActionPanelBookCoverAcquisitionPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelBookCoverAcquisitionPhase(SorcererStreetMap Map, BookCovers.Cover AcquiredCover)
            : base(PanelName, Map, false)
        {
            this.AcquiredCover = AcquiredCover;
            sprAcquiredCover = Map.Content.Load<Texture2D>(AcquiredCover.SurfacePath(10));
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
            AcquiredCover = BookCovers.GetCover(BR.ReadString());
            sprAcquiredCover = Map.Content.Load<Texture2D>(AcquiredCover.SurfacePath(10));
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendString(AcquiredCover.Model);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBookCoverAcquisitionPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;

            MenuHelper.DrawInfoBand(g, (int)(36 * Ratio), (int)(62 * Ratio));
            g.DrawString(Map.fntMenuText, "Book cover acquisition", new Vector2(115 * Ratio, 51 * Ratio), Color.White);

            int DrawnCoverSize = (int)(CoverSize * Ratio);
            g.Draw(sprAcquiredCover, new Rectangle((int)(639 * Ratio) - DrawnCoverSize / 2, (int)(320 * Ratio) - DrawnCoverSize / 2, DrawnCoverSize, DrawnCoverSize), Color.White);

            string AcquiredText = "Acquired " + AcquiredCover.Name;
            Vector2 TextSize = Map.fntMenuText.MeasureString(AcquiredText);
            int BoxWidth = (int)(TextSize.X + 80 * Ratio);
            int BoxHeight = (int)(TextSize.Y + 20 * Ratio);
            Vector2 TextCenter = new Vector2(639 * Ratio, 548 * Ratio);
            MenuHelper.DrawBox(g, new Vector2(TextCenter.X - BoxWidth / 2, TextCenter.Y - BoxHeight / 2), BoxWidth, BoxHeight);
            g.DrawStringCentered(Map.fntMenuText, AcquiredText, TextCenter, Color.White);

            MenuHelper.DrawInfoBand(g, (int)(622 * Ratio), (int)(62 * Ratio));
        }
    }
}
