using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// How far a scene is in the dialogue its story waits for: a page holds the frame of the story, so what starts or stops while it is read goes by the
    /// page and the time it has been on screen.
    /// </summary>
    public class EditedScenePageClock
    {
        public const int NoPage = -1;

        /// <summary>
        /// The page shown last, from 0, and the frames it has been on screen. It stays the last one until another page shows.
        /// </summary>
        public int PageIndex;
        public int PageFrame;

        /// <summary>
        /// The frame of the story that page holds.
        /// </summary>
        public int StoryFrame;
        private SceneDialoguePage ShownPage;

        public EditedScenePageClock()
        {
            Restart();
        }

        public void Restart()
        {
            PageIndex = NoPage;
            PageFrame = 0;
            StoryFrame = 0;
            ShownPage = null;
        }

        /// <summary>
        /// One frame more of the scene, just updated.
        /// </summary>
        public void Step(CinematicPlayback Playback)
        {
            SceneDialoguePage WaitingPage = Playback.WaitingPage;
            if (WaitingPage == null)
            {
                return;
            }

            if (WaitingPage != ShownPage || Playback.Frame != StoryFrame)
            {
                SetPage(Playback, 0);
            }
            else
            {
                ++PageFrame;
            }
        }

        /// <summary>
        /// The page the scene waits on, on screen for that many frames.
        /// </summary>
        public void SetPage(CinematicPlayback Playback, int NewPageFrame)
        {
            ShownPage = Playback.WaitingPage;
            PageIndex = NoPage;
            PageFrame = NewPageFrame;
            StoryFrame = Playback.Frame;
            foreach (SceneDialogue ActiveDialogue in Playback.PlayingRoute.ListDialogue)
            {
                int ActiveIndex = ActiveDialogue.ListPage.IndexOf(ShownPage);
                if (ShownPage != null && ActiveIndex >= 0)
                {
                    PageIndex = ActiveIndex;
                    return;
                }
            }
        }
    }
}
