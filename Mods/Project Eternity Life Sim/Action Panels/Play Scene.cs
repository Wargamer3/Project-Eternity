using Microsoft.Xna.Framework;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Plays a scene in a building of the world, with the people it finds there, in the pane of the player who watches it. The rest of the world goes on.
    /// It closes without playing when someone the scene needs is missing or busy.
    /// </summary>
    public class ActionPanelPlayScene : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "PlayScene";

        private readonly string ScenePath;
        private readonly BuildingZone Lot;
        private SceneChain Chain;
        private SceneCast Cast;
        private LifeSimSceneWorld SceneWorld;
        // Null until the animations of the scene are read.
        private CinematicPlayback Playback;

        // ScenePath: from the content folder, such as Scenes/Life Sim/Welcome.pes. The scene counts its positions from the origin of the lot.
        public ActionPanelPlayScene(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string ScenePath, BuildingZone Lot)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            this.ScenePath = ScenePath;
            this.Lot = Lot;
        }

        public override void OnSelect()
        {
            Chain = new SceneChain(ScenePath, MapManager.Content.RootDirectory);
            Cast = new SceneCast(Owner.Session.Controlled, Lot);
            SceneWorld = new LifeSimSceneWorld(Owner, MapManager, new SceneAnchor(Lot.OriginX, Lot.OriginY, Lot.Level), Cast);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Playback == null)
            {
                StartWhenReady();
                return;
            }

            SceneWorld.Update(gameTime);
            if (Owner.CancelPressed())
            {
                Skip();
                return;
            }

            AdvanceScene(gameTime);
            if (Playback.Finished)
            {
                EndScene();
            }
        }

        private void StartWhenReady()
        {
            if (!Cast.IsReady(Chain))
            {
                RemoveFromPanelList(this);
            }
            else if (Cast.ReadClips(Chain))
            {
                Playback = new CinematicPlayback(Chain.ListScene[0], GameScreen.GraphicsDevice, MapManager.Content, Owner.Session.Controlled.Name, string.Empty, string.Empty, SceneWorld);
                Playback.PlayFrom(0);
            }
        }

        // A skipped scene still asks what it has to ask.
        private void Skip()
        {
            if (Playback.IsPlayingVideo)
            {
                Playback.SkipVideo();
            }
            else if (!Playback.SkipToChoice())
            {
                EndScene();
            }
        }

        private void AdvanceScene(GameTime gameTime)
        {
            bool ConfirmPressed = ActiveInputManager.InputConfirmPressed();
            if (ActiveInputManager.InputUpPressed())
            {
                Playback.MoveAnswerSelection(-1);
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                Playback.MoveAnswerSelection(1);
            }

            if (Playback.ChoosingAnswer && Owner.OwnsKeyboard && Owner.IsPaneClicked())
            {
                // A click gives the answer under the mouse, not the selected one.
                ConfirmPressed = false;
                Vector2 MousePosition = new Vector2(MouseHelper.MouseStateCurrent.X - Owner.Pane.X, MouseHelper.MouseStateCurrent.Y - Owner.Pane.Y);
                int ClickedAnswer = Playback.GetAnswerAt(GetCanvas(), MousePosition);
                if (ClickedAnswer >= 0)
                {
                    Playback.ChooseAnswer(ClickedAnswer);
                }
            }

            Playback.Update(gameTime.ElapsedGameTime.TotalSeconds, ConfirmPressed);
            if (Playback.PendingSignal.Length > 0)
            {
                // Nothing in the world answers a signal: the scene goes on.
                Playback.CompleteSignal(Playback.PendingSignal);
            }
        }

        private void EndScene()
        {
            SceneWorld.TakeBack(Playback.ReturnCharactersToWorld());
            Playback.Dispose();
            RemoveFromPanelList(this);
        }

        private Rectangle GetCanvas()
        {
            return new Rectangle(0, 0, Owner.Pane.Width, Owner.Pane.Height);
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPlayScene(Owner, MapManager, ListActionMenuChoice, ScenePath, Lot);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Playback == null)
            {
                MapManager.DrawChunks(g, Owner.Camera, null, null, Owner.Session);
            }
            else
            {
                Playback.Draw(g, GetCanvas());
            }
        }
    }
}
