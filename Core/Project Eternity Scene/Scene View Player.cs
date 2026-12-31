using System.Collections.Generic;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Shows a scene in a game the way the Scene Workbench asks: held on a frame, or playing from it. The game makes the playback, draws it and disposes of it.
    /// </summary>
    public sealed class SceneViewPlayer
    {
        public readonly CinematicPlayback Playback;
        // The scene read from the request, that the playback plays.
        private readonly CinematicScene EditedScene;
        private SceneViewRequest AskedView;
        private bool IsPlaying;

        public SceneViewPlayer(CinematicPlayback Playback, CinematicScene EditedScene, SceneViewRequest AskedView)
        {
            this.Playback = Playback;
            this.EditedScene = EditedScene;
            this.AskedView = AskedView;
            Playback.FreeCamera = AskedView.FreeCamera;
            if (AskedView.Order == SceneViewRequest.Orders.Play)
            {
                FollowOrder();
            }
            else
            {
                // What played in the version before doesn't anymore.
                ShowAnswers();
                ShowFrame();
            }
        }

        /// <summary>
        /// Takes the next request on the same scene. IsAskedAgain: whether it came the same as the last one.
        /// </summary>
        public void Follow(SceneViewRequest AskedView, bool IsAskedAgain)
        {
            this.AskedView = AskedView;
            Playback.FreeCamera = AskedView.FreeCamera;
            // The same frame asked again only needs another picture, and playing from it is asked until the scene shows.
            bool IsFrameOrder = AskedView.Order == SceneViewRequest.Orders.Show || AskedView.Order == SceneViewRequest.Orders.Play;
            if (!IsAskedAgain || !IsFrameOrder)
            {
                FollowOrder();
            }
        }

        public void Update(double ElapsedSeconds)
        {
            if (IsPlaying)
            {
                Playback.Update(ElapsedSeconds, false);
                // The workbench only edits one scene: it stops where that one goes on to another.
                IsPlaying = !Playback.Finished && Playback.PlayingScenePath.Length == 0;
            }
        }

        // ListCharacter: those the game lends, as the cast has them.
        public SceneViewAnswer CreateAnswer(string PlaceName, byte[] ArrayCastByte, List<CinematicWorldCharacter> ListCharacter)
        {
            return new SceneViewAnswer(PlaceName, ArrayCastByte, ListCharacter, Playback, EditedScene, IsPlaying);
        }

        private void FollowOrder()
        {
            switch (AskedView.Order)
            {
                case SceneViewRequest.Orders.Show:
                    IsPlaying = false;
                    ShowAnswers();
                    ShowFrame();
                    break;

                case SceneViewRequest.Orders.Play:
                    IsPlaying = true;
                    ShowAnswers();
                    PlayFromFrame();
                    break;

                case SceneViewRequest.Orders.Confirm:
                    Confirm();
                    break;

                case SceneViewRequest.Orders.ChooseAnswer:
                    Playback.ChooseAnswer(AskedView.GivenAnswerIndex);
                    break;

                case SceneViewRequest.Orders.PressButton:
                    Playback.PressAskedButton();
                    break;
            }
        }

        private void ShowAnswers()
        {
            Playback.ListStoryAnswer.Clear();
            Playback.ListStoryAnswer.AddRange(AskedView.ListStoryAnswer);
            Playback.Facts = new SceneListedFacts(AskedView.ListTrueFact);
            Playback.ShowAnswers(AskedView.GetShownAnswers(EditedScene), AskedView.GetOpenAnswer(EditedScene));
        }

        private void ShowFrame()
        {
            SceneDialogue PageDialogue = AskedView.GetDialogue(EditedScene);
            if (PageDialogue == null)
            {
                Playback.ScrubTo(AskedView.Frame);
            }
            else
            {
                Playback.ScrubToPage(PageDialogue, AskedView.PageIndex, AskedView.Frame);
            }
        }

        private void PlayFromFrame()
        {
            SceneDialogue PageDialogue = AskedView.GetDialogue(EditedScene);
            if (PageDialogue == null)
            {
                Playback.PlayFrom(AskedView.Frame);
            }
            else
            {
                Playback.PlayFromPage(PageDialogue, AskedView.PageIndex, AskedView.Frame);
            }
        }

        private void Confirm()
        {
            if (Playback.PendingSignal.Length > 0)
            {
                Playback.CompleteSignal(Playback.PendingSignal);
            }
            else if (IsPlaying)
            {
                Playback.Update(0, true);
            }
        }
    }
}
