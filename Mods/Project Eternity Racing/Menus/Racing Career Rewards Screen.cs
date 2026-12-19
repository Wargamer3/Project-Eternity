using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What the finished series opened, the original's Fatal_UI_Unlocks over the darkened series menu: REWARDS in title_wide at 0.75 of its cells,
    /// centred in its heading, then m_sUnlocks at 0.4 of the regular font's cells, centred and wrapped: the career file's prefix, You now have access
    /// to:, and one line per new unlock from its UnlockMessages, as the original writes them (0x82d09150 in default.xex). Nothing new to tell skips
    /// the scene. Confirming closes it; then the series' success story shows when the player reached its story rank, or else its fail story, and the
    /// invitational's success story leads on to the leagues. A split screen series shows the first player's rewards and goes back to its series
    /// menu without a story, as Podium_Overlay_2p loads CupSelectMulti.
    /// </summary>
    public sealed class RacingCareerRewardsScreen : GameScreen
    {
        private const string HeadingText = "REWARDS";
        private const float HeadingTextScale = 0.75f;
        private const float HeadingCentreY = (0.27692f + 0.34358f) / 2f * RacingMenuArt.ReferenceHeight;
        private const float MessageTextScale = 0.4f;
        private const float MessageTop = 0.38889f * RacingMenuArt.ReferenceHeight;
        private const float MessageWidth = (0.99375f - 0.00625f) * RacingMenuArt.ReferenceWidth;

        private readonly RacingMenuSounds Sounds;
        private readonly RacingCareerSeriesRun SeriesRun;
        private readonly List<string> ListMessageLine;
        private readonly RacingMenuArt Art;
        private float MaterialTime;

        public RacingCareerRewardsScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerSeriesRun SeriesRun)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.SeriesRun = SeriesRun;
            ListMessageLine = new List<string>();
            MaterialTime = 0f;
        }

        public override void Load()
        {

            float MessageTextHeight = MessageTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RacingCareerCatalog Catalog = SeriesRun.Catalog;
            foreach (RacingCareerUnlock NewUnlock in SeriesRun.ListNewUnlock)
            {
                string UnlockMessage;
                if (Catalog.DicUnlockMessageByCategory.TryGetValue(NewUnlock.Category, out UnlockMessage))
                {
                    ListMessageLine.AddRange(RaceHudLayout.GetListWrappedLine(Art.RegularFont, UnlockMessage, MessageTextHeight, MessageWidth));
                }
            }

            if (ListMessageLine.Count > 0)
            {
                ListMessageLine.InsertRange(0, RaceHudLayout.GetListWrappedLine(Art.RegularFont, Catalog.UnlockMessagePrefix, MessageTextHeight, MessageWidth));
            }
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            MaterialTime += DeltaTime;
            Sounds.Update(DeltaTime);
            if (ListMessageLine.Count == 0)
            {
                CloseRewards();
                return;
            }

            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                CloseRewards();
            }
        }

        /// <summary>
        /// Closes the scene and opens the series' story for the player's rank, if the series has one, back in the menus' world with its music.
        /// </summary>
        private void CloseRewards()
        {
            RemoveScreen(this);
            Sounds.StartMenuMusic();
            if (SeriesRun.IsSplitScreen())
            {
                return;
            }

            RacingCareerSeries FinishedSeries = SeriesRun.Series;
            bool HasReachedSuccessRank = SeriesRun.HasReachedSuccessRank();
            string StoryKey = FinishedSeries.FailStoryKey;
            if (HasReachedSuccessRank)
            {
                StoryKey = FinishedSeries.SuccessStoryKey;
            }

            if (StoryKey.Length == 0)
            {
                return;
            }

            RacingCareerStoryScreen.Closings Closing = RacingCareerStoryScreen.Closings.ReturnToMenu;
            if (HasReachedSuccessRank && FinishedSeries.Key == SeriesRun.Catalog.InvitationalSeriesKey)
            {
                Closing = RacingCareerStoryScreen.Closings.OpenLeagues;
            }

            PushScreen(new RacingCareerStoryScreen(Sounds, Art, SeriesRun.Catalog, SeriesRun.Progress, SeriesRun.Catalog.DicStoryByKey[StoryKey], Closing));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (ListMessageLine.Count == 0)
            {
                return;
            }

            g.End();
            Art.DrawBackgroundOverlay(g, MaterialTime, 1f);
            Art.Begin(g, MaterialTime);

            Art.UseText(RacingMenuTextMaterial.Plain);
            float HeadingTextHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            RaceHudLayout.DrawCenteredText(g, Art.TitleFont, HeadingText, new Vector2(RacingMenuArt.ReferenceWidth / 2f, HeadingCentreY), HeadingTextHeight, Color.White);

            float MessageTextHeight = MessageTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            for (int L = 0; L < ListMessageLine.Count; ++L)
            {
                Vector2 LineCentre = new Vector2(RacingMenuArt.ReferenceWidth / 2f, MessageTop + (L + 0.5f) * MessageTextHeight);
                RaceHudLayout.DrawCenteredText(g, Art.RegularFont, ListMessageLine[L], LineCentre, MessageTextHeight, Color.White);
            }

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
