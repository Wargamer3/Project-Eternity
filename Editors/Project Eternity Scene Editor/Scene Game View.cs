using System;
using System.Collections.Generic;
using System.Diagnostics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The scene as the open game shows it in its world: what to ask the game next, and what it last answered. A still scene is asked again and again, since the world
    /// goes on living around it.
    /// </summary>
    public sealed class SceneGameView : IDisposable
    {
        private const int StillDelay = 100;
        // While no game answers or it refuses the scene.
        private const int RetryDelay = 1000;

        private readonly SceneGameLink Link;
        private readonly Stopwatch AnswerClock;
        private SceneViewRequest AskedView;
        // The request on its way; the scene may have changed since.
        private SceneViewRequest SentView;
        private SceneViewRequest.Orders SentOrder;
        // Whether something changed since the last request was sent.
        private bool ViewChanged;
        // Whether the game plays from the frame the workbench asked for last. Until then its answers are those of what it showed before.
        private bool PlayStarted;

        public bool IsOn { get; private set; }
        // Null while no game answers.
        public SceneViewAnswer GameAnswer { get; private set; }
        // Whether the game showed the scene. Its last picture stays while the game takes a changed scene again.
        public bool HasPicture { get; private set; }
        public bool PlayEnded { get; private set; }

        public SceneViewPicture Picture
        {
            get
            {
                return Link.Picture;
            }
        }

        // Whether the workbench plays the scene in the game, even before the game does.
        public bool IsPlaying
        {
            get
            {
                return AskedView.Order != SceneViewRequest.Orders.Show;
            }
        }

        // Whether the last answer tells where the playing scene is.
        public bool FollowsPlay
        {
            get
            {
                return IsPlaying && PlayStarted && GameAnswer != null && GameAnswer.State == SceneViewAnswer.States.Shown;
            }
        }

        public SceneGameView()
        {
            Link = new SceneGameLink();
            AnswerClock = new Stopwatch();
            AskedView = new SceneViewRequest(string.Empty, new CinematicScene());
        }

        public void TurnOn()
        {
            IsOn = true;
        }

        public void TurnOff()
        {
            IsOn = false;
            GameAnswer = null;
            HasPicture = false;
            PlayEnded = true;
        }

        /// <summary>
        /// The scene to show from now on. Its answers, its view and its frame must be given again.
        /// </summary>
        public void ReadScene(string ScenePath, CinematicScene Scene)
        {
            AskedView = new SceneViewRequest(ScenePath, Scene);
            PlayStarted = false;
            ViewChanged = true;
        }

        public void ShowAnswers(HashSet<SceneAnswer> SetShownAnswer, List<string> ListStoryAnswer, List<string> ListTrueFact, SceneAnswer OpenAnswer)
        {
            AskedView.ListStoryAnswer.Clear();
            AskedView.ListStoryAnswer.AddRange(ListStoryAnswer);
            AskedView.ListTrueFact.Clear();
            AskedView.ListTrueFact.AddRange(ListTrueFact);
            AskedView.SetAnswers(SetShownAnswer, OpenAnswer);
            ViewChanged = true;
        }

        public void ShowCamera(SceneCameraPose FreeCamera)
        {
            AskedView.FreeCamera = FreeCamera;
            ViewChanged = true;
        }

        /// <summary>
        /// Holds a frame of a page of a dialogue, or one of the scene when PageDialogue is null.
        /// </summary>
        public void Show(SceneDialogue PageDialogue, int PageIndex, int Frame)
        {
            AskedView.SetFrame(PageDialogue, PageIndex, Frame);
            AskedView.Order = SceneViewRequest.Orders.Show;
            PlayStarted = false;
            PlayEnded = false;
            ViewChanged = true;
        }

        public void Play(SceneDialogue PageDialogue, int PageIndex, int Frame)
        {
            AskedView.SetFrame(PageDialogue, PageIndex, Frame);
            AskedView.Order = SceneViewRequest.Orders.Play;
            PlayStarted = false;
            PlayEnded = false;
        }

        /// <summary>
        /// Goes on past the page or the signal the scene waits on.
        /// </summary>
        public void Confirm()
        {
            if (FollowsPlay)
            {
                AskedView.Order = SceneViewRequest.Orders.Confirm;
            }
        }

        public void ChooseAnswer(int AnswerIndex)
        {
            if (FollowsPlay)
            {
                AskedView.Order = SceneViewRequest.Orders.ChooseAnswer;
                AskedView.GivenAnswerIndex = AnswerIndex;
            }
        }

        /// <summary>
        /// Presses the button the scene asks for.
        /// </summary>
        public void PressButton()
        {
            if (FollowsPlay)
            {
                AskedView.Order = SceneViewRequest.Orders.PressButton;
            }
        }

        /// <summary>
        /// Asks for the next picture, once it is due.
        /// </summary>
        public void Ask()
        {
            if (!IsOn || Link.IsWaiting || (AnswerClock.IsRunning && AnswerClock.ElapsedMilliseconds < GetDelay()))
            {
                return;
            }

            SentView = AskedView;
            SentOrder = AskedView.Order;
            ViewChanged = false;
            Link.Send(AskedView);
        }

        private int GetDelay()
        {
            if (GameAnswer == null || GameAnswer.State == SceneViewAnswer.States.Refused)
            {
                return RetryDelay;
            }

            if (GameAnswer.State == SceneViewAnswer.States.Shown && (ViewChanged || IsPlaying))
            {
                return 0;
            }

            return StillDelay;
        }

        /// <summary>
        /// Whether the game answered since the last call, or stopped answering.
        /// </summary>
        public bool ReceiveAnswer()
        {
            if (!Link.ReceiveAnswer() || !IsOn)
            {
                return false;
            }

            AnswerClock.Restart();
            GameAnswer = Link.GameAnswer;
            if (GameAnswer == null || GameAnswer.State == SceneViewAnswer.States.Refused)
            {
                HasPicture = false;
                PlayEnded = true;
            }
            else if (GameAnswer.State == SceneViewAnswer.States.GettingReady)
            {
                // A scene that was playing stops when the game has to take it again.
                PlayEnded = PlayStarted;
            }
            else
            {
                HasPicture = true;
                if (IsPlaying && SentView == AskedView)
                {
                    FollowPlay();
                }
            }

            return true;
        }

        // An order is over once it was sent, but playing from a frame is asked until the game shows the scene.
        private void FollowPlay()
        {
            if (SentOrder == SceneViewRequest.Orders.Play && AskedView.Order == SentOrder)
            {
                PlayStarted = true;
            }

            if (!PlayStarted)
            {
                return;
            }

            if (AskedView.Order == SentOrder)
            {
                AskedView.Order = SceneViewRequest.Orders.KeepPlaying;
            }

            PlayEnded = !GameAnswer.IsPlaying;
        }

        /// <summary>
        /// The dialogue whose page waits for the player in the last answer; null when none does.
        /// </summary>
        public SceneDialogue GetWaitingDialogue()
        {
            return SentView.GetWaitingDialogue(GameAnswer);
        }

        /// <summary>
        /// The answer last given while the scene plays; null before the first one.
        /// </summary>
        public SceneAnswer GetChosenAnswer()
        {
            return SentView.GetChosenAnswer(GameAnswer);
        }

        /// <summary>
        /// The button the player has to press in the last answer; null when there is none.
        /// </summary>
        public SceneButtonPrompt GetAskedPrompt()
        {
            return SentView.GetAskedPrompt(GameAnswer);
        }

        /// <summary>
        /// The frame the game is on, counted along a route of the scene; -1 when that route doesn't go through it.
        /// </summary>
        public int GetRouteFrame(CinematicScene Route)
        {
            return SentView.GetRouteFrame(GameAnswer, Route);
        }

        public void Dispose()
        {
            Link.Dispose();
        }
    }
}
