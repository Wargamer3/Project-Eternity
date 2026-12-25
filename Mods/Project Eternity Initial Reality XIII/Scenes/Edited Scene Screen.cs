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
        // Null until the scene is loaded.
        private SceneViewPlayer ViewPlayer;
        private bool IsLoadingShown;
        private double SilentSeconds;

        public EditedSceneScreen(WorkbenchLink Link)
            : base()
        {
            this.Link = Link;
            DicSceneEventByType = CinematicScene.LoadAllSceneEvents();
            Library = new ModelLibrary();
            ListWorldCharacter = new List<CinematicWorldCharacter>();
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

            if (ViewPlayer == null)
            {
                if (IsLoadingShown)
                {
                    LoadScene();
                }
            }
            else
            {
                ViewPlayer.Update(gameTime.ElapsedGameTime.TotalSeconds);
            }
        }

        private void TakeRequest()
        {
            SilentSeconds = 0;
            SceneViewRequest PreviousView = AskedView;
            AskedView = Link.AskedView;
            if (ViewPlayer == null)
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
                ViewPlayer.Follow(AskedView, Link.IsAskedAgain);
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

            if (ViewPlayer != null)
            {
                ViewPlayer.Playback.Dispose();
            }

            CinematicScene EditedScene = SceneSnapshot.Read(AskedView.ArraySceneByte, DicSceneEventByType);
            CinematicPlayback Playback = Stage.CreatePlayback(EditedScene, Library);
            Library.ForgetUnusedFiles();
            ViewPlayer = new SceneViewPlayer(Playback, EditedScene, AskedView);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (ViewPlayer == null)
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

            if (ViewPlayer == null)
            {
                Link.Answer(SceneViewAnswer.States.GettingReady, PlaceName);
                return;
            }

            // The texts of the scene are still in the batch the game began: it is ended for the picture, and begun again the same way.
            g.End();
            Link.AnswerWithScreen(ViewPlayer.CreateAnswer(PlaceName, ArrayCastByte, ListWorldCharacter), GraphicsDevice);
            g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
        }

        private void CloseScene()
        {
            if (ViewPlayer != null)
            {
                ViewPlayer.Playback.Dispose();
                ViewPlayer = null;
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
