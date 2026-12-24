using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Shows a scene while the Scene Workbench edits it: held on the frame the workbench is on, or playing from there. Each request of the workbench is answered
    /// with what is on the screen. It closes by itself once the workbench asks nothing more.
    /// </summary>
    public sealed class EditedSceneScreen : GameScreen
    {
        // Shown by the workbench as the place where the scene is.
        private const string PlaceName = "Initial Reality XIII";
        private const double LongestSilenceSeconds = 5;

        private readonly WorkbenchLink Link;
        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;
        // The models the engine draws; the stage keeps its own from one version of the scene to the next.
        private readonly ModelLibrary Library;
        // The scene owns everyone it shows: nobody is lent to the workbench.
        private readonly List<CinematicWorldCharacter> ListWorldCharacter;
        private LoadingNotice Notice;
        private StageWorld Stage;
        private byte[] ArrayCastByte;
        // The request on screen; null before the first one.
        private SceneViewRequest AskedView;
        private CinematicScene EditedScene;
        // Null until the scene is loaded.
        private CinematicPlayback Playback;
        private bool IsPlaying;
        private bool IsLoadingShown;
        private double SilentSeconds;

        public EditedSceneScreen(WorkbenchLink Link)
            : base()
        {
            this.Link = Link;
            DicSceneEventByType = CinematicScene.LoadAllSceneEvents();
            Library = new ModelLibrary();
            ListWorldCharacter = new List<CinematicWorldCharacter>();
            IsPlaying = false;
            IsLoadingShown = false;
            SilentSeconds = 0;
            RequireFocus = true;
            RequireDrawFocus = true;
        }

        public override void Load()
        {
            Notice = new LoadingNotice(Content);
        }

        public override void Update(GameTime gameTime)
        {
            SilentSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (Link.IsWaiting && Link.AskedView != AskedView)
            {
                TakeRequest();
            }

            if (SilentSeconds >= LongestSilenceSeconds)
            {
                RemoveScreen(this);
                return;
            }

            if (Playback == null)
            {
                if (IsLoadingShown)
                {
                    LoadScene();
                }
            }
            else if (IsPlaying)
            {
                Playback.Update(gameTime.ElapsedGameTime.TotalSeconds, false);
                // The workbench only edits one scene: it stops where that one goes on to another.
                IsPlaying = !Playback.Finished && Playback.PlayingScenePath.Length == 0;
            }
        }

        private void TakeRequest()
        {
            SilentSeconds = 0;
            SceneViewRequest PreviousView = AskedView;
            AskedView = Link.AskedView;
            if (Playback == null)
            {
                return;
            }

            if (AskedView.ScenePath != PreviousView.ScenePath)
            {
                CloseScene();
            }
            else if (!AskedView.HoldsSameScene(PreviousView))
            {
                LoadScene();
            }
            else
            {
                Playback.FreeCamera = AskedView.FreeCamera;
                // The same frame asked again only needs another picture, and playing from it is asked until the scene shows.
                bool IsFrameOrder = AskedView.Order == SceneViewRequest.Orders.Show || AskedView.Order == SceneViewRequest.Orders.Play;
                if (!Link.IsAskedAgain || !IsFrameOrder)
                {
                    FollowOrder();
                }
            }
        }

        private void LoadScene()
        {
            if (Stage == null)
            {
                Stage = new StageWorld(GraphicsDevice, Content);
                SceneViewCast ViewCast = new SceneViewCast();
                ViewCast.ReadWorld(Stage, ListWorldCharacter);
                ArrayCastByte = ViewCast.Write();
            }

            if (Playback != null)
            {
                Playback.Dispose();
            }

            EditedScene = SceneSnapshot.Read(AskedView.ArraySceneByte, DicSceneEventByType);
            Playback = Stage.CreatePlayback(EditedScene, Library);
            Library.ForgetUnusedFiles();
            Playback.FreeCamera = AskedView.FreeCamera;
            IsPlaying = false;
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
            }
        }

        private void ShowAnswers()
        {
            Playback.ListStoryAnswer.Clear();
            Playback.ListStoryAnswer.AddRange(AskedView.ListStoryAnswer);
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

        public override void Draw(CustomSpriteBatch g)
        {
            if (Playback == null)
            {
                // The workbench hears that the scene gets ready before the loading, which keeps the game busy.
                if (AskedView != null)
                {
                    IsLoadingShown = true;
                    NextUpdateLoadsContent = true;
                }

                Notice.Draw(g);
                return;
            }

            Stage.DrawScene(g, new Rectangle(0, 0, Constants.Width, Constants.Height));
        }

        public override void EndDraw(CustomSpriteBatch g)
        {
            // A request that opens the screen is taken in its first update.
            if (!Link.IsWaiting || Link.AskedView != AskedView)
            {
                return;
            }

            if (Playback == null)
            {
                Link.Answer(SceneViewAnswer.States.GettingReady, PlaceName);
                return;
            }

            // The texts of the scene are still in the batch the game began: it is ended for the picture, and begun again the same way.
            g.End();
            Link.AnswerWithScreen(new SceneViewAnswer(PlaceName, ArrayCastByte, ListWorldCharacter, Playback, EditedScene, IsPlaying), GraphicsDevice);
            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
        }

        private void CloseScene()
        {
            if (Playback != null)
            {
                Playback.Dispose();
                Playback = null;
            }

            if (Stage != null)
            {
                Stage.Dispose();
                Stage = null;
            }

            IsLoadingShown = false;
        }

        public override void Unload()
        {
            CloseScene();
        }
    }
}
