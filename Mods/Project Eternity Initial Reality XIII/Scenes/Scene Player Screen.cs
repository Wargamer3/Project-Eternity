using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Plays a scene of the scene editor on the whole screen. Confirm goes on with the dialogues that wait, cancel skips the scene.
    /// </summary>
    public sealed class ScenePlayerScreen : GameScreen
    {
        private readonly string ScenePath;
        private readonly SceneButtonReader ButtonReader;
        private StageWorld Stage;
        private CinematicPlayback Playback;
        private LoadingNotice Notice;
        private bool IsLoadingShown;
        private bool WasConfirmHeld;

        public ScenePlayerScreen(string ScenePath)
            : base()
        {
            this.ScenePath = ScenePath;
            ButtonReader = new SceneButtonReader();
            IsLoadingShown = false;
            WasConfirmHeld = false;
            RequireFocus = true;
            RequireDrawFocus = true;
        }

        public override void Load()
        {
            Notice = new LoadingNotice(Content);
        }

        public override void Update(GameTime gameTime)
        {
            if (Playback == null)
            {
                if (IsLoadingShown)
                {
                    LoadPlayback();
                }

                return;
            }

            ButtonReader.Read(Playback);
            if (InputHelper.InputCancelPressed() && !Playback.HoldsButtons)
            {
                SkipScene();
                return;
            }

            if (InputHelper.InputUpPressed())
            {
                Playback.MoveAnswerSelection(-1);
            }
            else if (InputHelper.InputDownPressed())
            {
                Playback.MoveAnswerSelection(1);
            }

            bool IsConfirmHeld = InputHelper.InputConfirmHold();
            Playback.Update(gameTime.ElapsedGameTime.TotalSeconds, IsConfirmHeld && !WasConfirmHeld, IsConfirmHeld);
            WasConfirmHeld = IsConfirmHeld;
            // No screen of the game answers the signals of a scene.
            if (Playback.PendingSignal.Length > 0)
            {
                Playback.CompleteSignal(Playback.PendingSignal);
            }

            if (Playback.Finished)
            {
                RemoveScreen(this);
            }
        }

        private void LoadPlayback()
        {
            CinematicScene PlayedScene = new CinematicScene(ScenePath);
            Stage = new StageWorld(GraphicsDevice, Content);
            ModelLibrary Library = new ModelLibrary();
            Playback = Stage.CreatePlayback(PlayedScene, Library);
            Playback.Facts = new StoryFacts();
            // The models are made: the game has no more use for their files.
            Library.Clear();
            WasConfirmHeld = InputHelper.InputConfirmHold();
            Playback.PlayFrom(0);
        }

        // Skips the video on screen, or goes to the next choice of the player; a scene without another one ends.
        private void SkipScene()
        {
            if (Playback.IsPlayingVideo)
            {
                Playback.SkipVideo();
            }
            else if (!Playback.SkipToChoice())
            {
                RemoveScreen(this);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Playback != null)
            {
                Stage.DrawScene(g, new Rectangle(0, 0, Constants.Width, Constants.Height));
                return;
            }

            IsLoadingShown = true;
            NextUpdateLoadsContent = true;
            Notice.Draw(g);
        }

        public override void Unload()
        {
            if (Playback != null)
            {
                Playback.Dispose();
                Stage.Dispose();
            }
        }
    }
}
