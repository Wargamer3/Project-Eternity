using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Shows a scene in the world while the Scene Workbench edits it: held on the frame the workbench is on, or playing from there. A changed scene is taken again
    /// from its start. It closes by itself once the workbench asks nothing more, and puts everyone back where they were.
    /// </summary>
    public class ActionPanelShowEditedScene : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ShowEditedScene";
        private const double LongestSilenceSeconds = 5d;

        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;
        private readonly ModelLibrary Library;
        // The last request of the workbench, and the same as it came.
        private SceneViewRequest AskedView;
        private byte[] ArrayAskedByte;
        private double SilentSeconds;
        // Null when the scene has nowhere to show.
        private EditedScenePlace Place;
        private SceneCast Cast;
        private SceneViewCast ViewCast;
        // Why the scene can't show; empty while it does or gets ready.
        private string Refusal;
        // The scene of the request; null before one could be read.
        private CinematicScene EditedScene;
        private SceneOpening Opening;
        // Null until the people of the scene are ready.
        private CinematicPlayback Playback;
        private List<CinematicWorldCharacter> ListLentCharacter;
        private byte[] ArrayCastByte;
        private bool IsPlaying;

        // DicSceneEventByType: every kind of event a scene can hold. Library: keeps the model files from one version of the scene to the next.
        public ActionPanelShowEditedScene(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, Dictionary<string, SceneEvent> DicSceneEventByType,
            ModelLibrary Library)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            this.DicSceneEventByType = DicSceneEventByType;
            this.Library = Library;
            ArrayAskedByte = Array.Empty<byte>();
            Refusal = string.Empty;
        }

        public override void OnSelect()
        {
        }

        public bool IsRefused()
        {
            return Refusal.Length > 0;
        }

        // The part of the screen the scene is drawn in.
        public Rectangle GetPane()
        {
            return Owner.Pane;
        }

        public void Ask(byte[] ArrayRequestByte, GameTime gameTime)
        {
            SilentSeconds = 0d;
            bool IsSameRequest = ArrayRequestByte.AsSpan().SequenceEqual(ArrayAskedByte);
            SceneViewRequest PreviousView = AskedView;
            ArrayAskedByte = ArrayRequestByte;
            AskedView = new SceneViewRequest(ArrayRequestByte);
            if (PreviousView == null || !AskedView.HoldsSameScene(PreviousView))
            {
                PutSceneBack();
                if (PreviousView == null || AskedView.ScenePath != PreviousView.ScenePath)
                {
                    FindPlace();
                }

                if (Place != null)
                {
                    OpenScene();
                    ShowWhenReady(gameTime);
                }
            }
            else if (Playback != null)
            {
                Playback.FreeCamera = AskedView.FreeCamera;
                // The same frame asked again only needs another picture, and playing from it is asked until the scene shows.
                bool IsRepeatedFrame = IsSameRequest && (AskedView.Order == SceneViewRequest.Orders.Show || AskedView.Order == SceneViewRequest.Orders.Play);
                if (!IsRepeatedFrame)
                {
                    FollowOrder();
                }
            }
        }

        private void FindPlace()
        {
            Place = EditedScenePlace.Find(MapManager, AskedView.ScenePath, out Refusal);
            if (Place != null)
            {
                Cast = new SceneCast(RemoteQuery.GetCharacter(MapManager, null), Place.Lot);
                ViewCast = new SceneViewCast();
                Cast.AddWorldNames(ViewCast);
            }
        }

        private void OpenScene()
        {
            EditedScene = SceneSnapshot.Read(AskedView.ArraySceneByte, DicSceneEventByType);
            Refusal = string.Join(Environment.NewLine, new SceneIssues(EditedScene).ListMissingFile);
            if (Refusal.Length == 0)
            {
                SceneChain Chain = new SceneChain(EditedScene, MapManager.Content.RootDirectory);
                Opening = new SceneOpening(Owner, MapManager, Chain, RemoteQuery.GetCharacter(MapManager, null), Cast, Place.Anchor);
            }
        }

        private void ShowWhenReady(GameTime gameTime)
        {
            if (Refusal.Length > 0 || !Opening.IsReady(gameTime, out Refusal))
            {
                return;
            }

            Playback = Opening.CreateEditedPlayback(Library);
            Library.ForgetUnusedFiles();
            ListLentCharacter = Opening.SceneWorld.GetLentCharacters();
            ViewCast.ReadWorld(Opening.SceneWorld, ListLentCharacter);
            ArrayCastByte = ViewCast.Write();
            Playback.FreeCamera = AskedView.FreeCamera;
            // What was playing before the scene was taken again isn't anymore.
            if (AskedView.Order == SceneViewRequest.Orders.Play)
            {
                FollowOrder();
            }
            else
            {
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
                Playback.Update(0d, true);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SilentSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (SilentSeconds >= LongestSilenceSeconds)
            {
                PutSceneBack();
                RemoveFromPanelList(this);
                return;
            }

            if (Playback == null)
            {
                ShowWhenReady(gameTime);
            }
            else
            {
                Opening.SceneWorld.Update(gameTime);
                AdvanceScene(gameTime);
            }

            if (IsRefused())
            {
                RemoveFromPanelList(this);
            }
        }

        // The workbench only edits one scene: it stops where that one goes on to another.
        private void AdvanceScene(GameTime gameTime)
        {
            if (IsPlaying)
            {
                Playback.Update(gameTime.ElapsedGameTime.TotalSeconds, false);
                IsPlaying = !Playback.Finished && Playback.PlayingScenePath.Length == 0;
            }
        }

        public SceneViewAnswer GetAnswer()
        {
            if (IsRefused())
            {
                return new SceneViewAnswer(SceneViewAnswer.States.Refused, Refusal);
            }

            if (Playback == null)
            {
                return new SceneViewAnswer(SceneViewAnswer.States.GettingReady, Place.Name);
            }

            return new SceneViewAnswer(Place.Name, ArrayCastByte, ListLentCharacter, Playback, EditedScene, IsPlaying);
        }

        private void PutSceneBack()
        {
            if (Playback != null)
            {
                Playback.ReturnCharactersToWorld();
                Opening.SceneWorld.PutBack();
                Playback.Dispose();
                Playback = null;
            }

            IsPlaying = false;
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
            return new ActionPanelShowEditedScene(Owner, MapManager, ListActionMenuChoice, DicSceneEventByType, Library);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Playback == null)
            {
                MapManager.DrawChunks(g, Owner.Camera, null, null, Owner.Session);
            }
            else
            {
                Playback.Draw(g, new Rectangle(0, 0, Owner.Pane.Width, Owner.Pane.Height));
            }
        }
    }
}
