using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Plays a scene in the world, with the people it finds there, in the pane of the player who watches it. The rest of the world goes on. It closes
    /// without playing when someone the scene needs is missing or busy.
    /// </summary>
    public class ActionPanelPlayScene : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "PlayScene";

        private readonly SceneRun SceneRun;
        private readonly BuildingZone Lot;
        private readonly SceneAnchor Anchor;
        private readonly PlayerSceneButtons SceneButtons;
        private SceneOpening Opening;
        // Null until the animations of the scene are read.
        private CinematicPlayback Playback;

        // Lot: the building whose workers the scene names, or null outside of one. Anchor: what the scene counts its positions from.
        public ActionPanelPlayScene(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, SceneRun SceneRun, BuildingZone Lot, SceneAnchor Anchor)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            this.SceneRun = SceneRun;
            this.Lot = Lot;
            this.Anchor = Anchor;
            SceneButtons = new PlayerSceneButtons(Owner);
        }

        public override void OnSelect()
        {
            SceneChain Chain = new SceneChain(SceneCatalog.GetScenePath(SceneRun.SceneName), MapManager.Content.RootDirectory);
            Opening = new SceneOpening(Owner, MapManager, Chain, SceneRun.WatchingCharacter, new SceneCast(SceneRun.WatchingCharacter, Lot), Anchor);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Playback == null)
            {
                StartWhenReady(gameTime);
                return;
            }

            Opening.SceneWorld.Update(gameTime);
            SceneButtons.Read(Playback);
            if (Owner.CancelPressed() && !Playback.HoldsButtons)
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

        private void StartWhenReady(GameTime gameTime)
        {
            string Refusal;
            bool IsReady = Opening.IsReady(gameTime, out Refusal);
            if (Refusal.Length > 0)
            {
                Close(Refusal);
            }
            else if (IsReady)
            {
                Playback = Opening.CreatePlayback();
                Playback.ListStoryAnswer.AddRange(SceneRun.WatchingCharacter.Story.ListStoryAnswer);
                Playback.AnswerChosen += RememberChosenAnswer;
                if (Playback.AsksButtons)
                {
                    Playback.SetPromptDisplay(new PlayerPromptDisplay(GameScreen.GraphicsDevice, MapManager.Content, Owner));
                }

                Playback.PlayFrom(0);
                SceneRun.Start();
            }
        }

        private void Close(string Refusal)
        {
            RemoveFromPanelList(this);
            SceneRun.Refuse(Refusal);
        }

        private void RememberChosenAnswer(object sender, EventArgs e)
        {
            SceneRun.RememberAnswer(Playback.ChosenAnswer, Playback.PlayingScene.GetAllAnswers());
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
                // The graph does what it has for the signal at once, then the scene goes on.
                SceneRun.GiveSignal(Playback.PendingSignal);
                Playback.CompleteSignal(Playback.PendingSignal);
            }
        }

        private void EndScene()
        {
            Opening.SceneWorld.TakeBack(Playback.ReturnCharactersToWorld());
            Playback.AnswerChosen -= RememberChosenAnswer;
            Playback.Dispose();
            RemoveFromPanelList(this);
            // The panel under this one only points the camera at its next update: the frame until then would show where it looked before the scene.
            WorldAnchor.Look(Owner.Camera);
            SceneRun.End();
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
            return new ActionPanelPlayScene(Owner, MapManager, ListActionMenuChoice, SceneRun, Lot, Anchor);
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
