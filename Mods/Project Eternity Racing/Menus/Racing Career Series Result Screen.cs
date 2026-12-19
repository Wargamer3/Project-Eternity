using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The series result the original shows as it loads the podium, its loading screen 16_SeriesResult: the menu's metal background, the Rank
    /// panel with the player's series rank, name and combat champion line, then one line per event, Event N: at 0.5 of the regular font's cells
    /// centred in its label and the player's place in that event aligned right in its own, in the rank's colour. The podium loads at once here, so
    /// the screen waits for the player under Press A to continue, the scene's Continue label, instead of its Loading icon.
    /// </summary>
    public sealed class RacingCareerSeriesResultScreen : GameScreen
    {
        private const float PanelLeft = 0.42812f * RacingMenuArt.ReferenceWidth;
        private const float PanelTop = 0.11667f * RacingMenuArt.ReferenceHeight;
        private const float EventTextScale = 0.5f;
        private const float EventLabelLeft = 0.3332f * RacingMenuArt.ReferenceWidth;
        private const float EventLabelRight = 0.54961f * RacingMenuArt.ReferenceWidth;
        private const float EventPlaceRight = 0.6668f * RacingMenuArt.ReferenceWidth;
        private const float ContinueTextScale = 0.4f;

        private static readonly float[] ArrayEventTop = new float[] { 0.50523f, 0.5594f, 0.61356f, 0.67051f };
        private static readonly float[] ArrayEventBottom = new float[] { 0.5719f, 0.62606f, 0.68023f, 0.73717f };
        private static readonly Rectangle ContinueBox = new Rectangle(0, (int)(0.86805f * RacingMenuArt.ReferenceHeight), (int)RacingMenuArt.ReferenceWidth, (int)(0.0389f * RacingMenuArt.ReferenceHeight));

        private readonly RacingMenuSounds Sounds;
        private readonly RacingCareerSeriesRun SeriesRun;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;

        public RacingCareerSeriesResultScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerSeriesRun SeriesRun)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.SeriesRun = SeriesRun;
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Frame.Update(gameTime);
            Sounds.Update(DeltaTime);
            if (!InputHelper.InputConfirmPressed())
            {
                return;
            }

            InputHelper.ResetState();
            Sounds.PlaySceneOpened();
            RemoveScreen(this);
            PushScreen(new RacingCareerPodiumScreen(Sounds, Art, SeriesRun));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Frame.DrawBackground(g);

            RacingCareerSeriesPlayer SoloPlayer = SeriesRun.ListLocalPlayer[0];
            Vector2 PanelTopLeft = new Vector2(PanelLeft, PanelTop);
            RacingRankBadge.DrawRank(g, Art, PanelTopLeft, SeriesRun.GetPlayerRank(SoloPlayer), 1f);
            RacingRankBadge.DrawName(g, Art, PanelTopLeft, SoloPlayer.PilotName, 1f);
            if (SeriesRun.HasMostCombatPoints(SoloPlayer.Pilot))
            {
                RacingRankBadge.DrawCombatChampion(g, Art, PanelTopLeft, 1f);
            }

            float EventTextHeight = EventTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            for (int E = 0; E < SoloPlayer.ListEventPlace.Count; ++E)
            {
                float EventCentreY = (ArrayEventTop[E] + ArrayEventBottom[E]) / 2f * RacingMenuArt.ReferenceHeight;
                int EventPlace = SoloPlayer.ListEventPlace[E];
                Art.UseText(RacingMenuTextMaterial.Plain);
                RaceHudLayout.DrawCenteredText(g, Art.RegularFont, "Event " + (E + 1) + ":", new Vector2((EventLabelLeft + EventLabelRight) / 2f, EventCentreY), EventTextHeight, Color.White);
                Art.UseText(RacingRankBadge.GetRankMaterial(EventPlace));
                RaceHudLayout.DrawRightAlignedText(g, Art.RegularFont, EventPlace.ToString(), new Vector2(EventPlaceRight, EventCentreY), EventTextHeight, Color.White);
            }

            float ContinueTextHeight = ContinueTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Vector4 ButtonA = RacingMenuButtonHint.ButtonACoordinates;
            RacingMenuIconLine.Draw(g, Art, Art.sprControllerButtons, ButtonA, "Press", "to continue", ContinueBox, ContinueTextHeight, RacingMenuTextMaterial.Plain, 1f);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
