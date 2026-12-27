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
        private SceneViewPlayer ViewPlayer;
        private List<CinematicWorldCharacter> ListLentCharacter;
        private byte[] ArrayCastByte;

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
            else if (ViewPlayer != null)
            {
                ViewPlayer.Follow(AskedView, IsSameRequest);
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

            CinematicPlayback Playback = Opening.CreateEditedPlayback(Library);
            Library.ForgetUnusedFiles();
            ListLentCharacter = Opening.SceneWorld.GetLentCharacters();
            ViewCast.ReadWorld(Opening.SceneWorld, ListLentCharacter);
            ArrayCastByte = ViewCast.Write();
            ViewPlayer = new SceneViewPlayer(Playback, EditedScene, AskedView);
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

            if (ViewPlayer == null)
            {
                ShowWhenReady(gameTime);
            }
            else
            {
                Opening.SceneWorld.Update(gameTime);
                ViewPlayer.Update(gameTime.ElapsedGameTime.TotalSeconds);
            }

            if (IsRefused())
            {
                RemoveFromPanelList(this);
            }
        }

        public SceneViewAnswer GetAnswer()
        {
            if (IsRefused())
            {
                return new SceneViewAnswer(SceneViewAnswer.States.Refused, Refusal);
            }

            if (ViewPlayer == null)
            {
                return new SceneViewAnswer(SceneViewAnswer.States.GettingReady, Place.Name);
            }

            return ViewPlayer.CreateAnswer(Place.Name, ArrayCastByte, ListLentCharacter);
        }

        private void PutSceneBack()
        {
            if (ViewPlayer != null)
            {
                ViewPlayer.Playback.ReturnCharactersToWorld();
                Opening.SceneWorld.PutBack();
                ViewPlayer.Playback.Dispose();
                ViewPlayer = null;
            }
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
            if (ViewPlayer == null)
            {
                MapManager.DrawChunks(g, Owner.Camera, null, null, Owner.Session);
            }
            else
            {
                ViewPlayer.Playback.Draw(g, new Rectangle(0, 0, Owner.Pane.Width, Owner.Pane.Height));
            }
        }
    }
}
