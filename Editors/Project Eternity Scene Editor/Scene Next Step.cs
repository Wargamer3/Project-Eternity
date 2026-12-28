using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Tells what a scene that shows nothing yet still needs, one thing at a time.
    /// </summary>
    public static class SceneNextStep
    {
        /// <summary>
        /// The next thing to do, or empty text when nothing is missing.
        /// </summary>
        public static string Describe(SceneShownPath ShownPath)
        {
            CinematicScene Scene = ShownPath.Scene;
            foreach (SceneModel StageModel in Scene.ListModel)
            {
                if (StageModel.ModelPath.Length == 0 && !StageModel.UseStoryPlayerModel)
                {
                    return "Next: select “" + StageModel.Name + "” on the Stage tab, then its ModelPath, and press “Browse asset”.";
                }
            }

            bool HasStage = Scene.ListModel.Count > 0 || Scene.ListWorldModel.Count > 0;
            bool ShowsSomething = HasStage;
            bool HasCamera = false;
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                HasCamera |= SceneTimeline.ListCameraCut.Count > 0;
                ShowsSomething |= SceneTimeline.ListAnimation.Count > 0 || SceneTimeline.ListOverlay.Count > 0 || SceneTimeline.ListVideo.Count > 0 || SceneTimeline.ListDialogue.Count > 0;
            }

            if (!ShowsSomething)
            {
                return "Next: add the place and the characters with “Add model” on the Stage tab.";
            }

            if (HasStage && !HasCamera)
            {
                return "No camera yet: open the box, then right-click “Camera changes” to add one.";
            }

            return DescribeEmptyPrompt(ShownPath);
        }

        private static string DescribeEmptyPrompt(SceneShownPath ShownPath)
        {
            foreach (CinematicScene SceneTimeline in ShownPath.Scene.GetAllTimelines())
            {
                foreach (SceneButtonPrompt Prompt in SceneTimeline.ListButtonPrompt)
                {
                    bool ShowsNothing = Prompt.ListAnswer[0].GetLength() == 0 && Prompt.ListAnswer[1].GetLength() == 0;
                    if (ShowsNothing && !ShownPath.IsJudgedLater(Prompt))
                    {
                        return "Next: double-click “" + Prompt.ListAnswer[0].Text + "” or “" + Prompt.ListAnswer[1].Text + "” under the QTE to show what it changes.";
                    }
                }
            }

            return string.Empty;
        }
    }
}
