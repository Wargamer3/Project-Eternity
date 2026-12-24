using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A page cut in two dialogues that follow each other: the scene waits for the button only a part of the time it is up. An item received ignores the
    /// button at first (a timed dialogue, then one that waits); a letter stays up while the screen fades (one that waits, then a timed one).
    /// </summary>
    public static class EditedScenePages
    {
        /// <summary>
        /// Whether a dialogue goes on with the last page of the one that ends as it starts, in the same box.
        /// </summary>
        public static bool IsContinued(CinematicScene PlayedRoute, SceneDialogue ActiveDialogue)
        {
            if (ActiveDialogue.ListPage.Count == 0)
            {
                return false;
            }

            foreach (SceneDialogue LastDialogue in PlayedRoute.ListDialogue)
            {
                int EndFrame = LastDialogue.Frame + 1;
                if (!LastDialogue.WaitForConfirm)
                {
                    EndFrame = LastDialogue.Frame + LastDialogue.Duration;
                }

                if (LastDialogue != ActiveDialogue && EndFrame == ActiveDialogue.Frame && LastDialogue.BoxAnimationPath == ActiveDialogue.BoxAnimationPath
                    && LastDialogue.ListPage.Count > 0 && LastDialogue.ListPage[LastDialogue.ListPage.Count - 1].Text == ActiveDialogue.ListPage[0].Text)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether the dialogue that starts on a frame goes on with the page before it.
        /// </summary>
        public static bool IsContinuedOn(CinematicScene PlayedRoute, int Frame)
        {
            foreach (SceneDialogue ActiveDialogue in PlayedRoute.ListDialogue)
            {
                if (ActiveDialogue.Frame == Frame && IsContinued(PlayedRoute, ActiveDialogue))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
