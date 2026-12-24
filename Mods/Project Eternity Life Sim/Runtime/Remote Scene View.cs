using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shows the scene the Scene Workbench edits in the pane of the first player, and sends the workbench that pane after each request.
    public sealed class RemoteSceneView
    {
        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;
        private readonly ModelLibrary Library;
        private readonly SceneViewPicture Picture;
        // The panel of the last request. It closes by itself: it only counts while it is among those of the player.
        private ActionPanelShowEditedScene OpenedPanel;
        // Answered at the end of the draw; null without one.
        private HttpListenerContext WaitingRequest;

        public RemoteSceneView()
        {
            DicSceneEventByType = CinematicScene.LoadAllSceneEvents();
            Library = new ModelLibrary();
            Picture = new SceneViewPicture();
        }

        public bool IsWaitingForPicture()
        {
            return WaitingRequest != null;
        }

        public void Ask(NavMapGameManager Manager, HttpListenerContext Request, GameTime gameTime)
        {
            WaitingRequest = Request;
            PlayerOverseer ShownPlayer = RemoteQuery.GetPlayer(Manager);
            bool IsOpen = OpenedPanel != null && ShownPlayer.ActionHolder.GetActionPanels().Contains(OpenedPanel);
            if (!IsOpen)
            {
                OpenedPanel = new ActionPanelShowEditedScene(ShownPlayer, Manager, ShownPlayer.ActionHolder, DicSceneEventByType, Library);
            }

            using MemoryStream BodyStream = new MemoryStream();
            Request.Request.InputStream.CopyTo(BodyStream);
            OpenedPanel.Ask(BodyStream.ToArray(), gameTime);
            if (!IsOpen && !OpenedPanel.IsRefused())
            {
                ShownPlayer.ActionHolder.AddToPanelListAndSelect(OpenedPanel);
            }
        }

        // Called once everything is drawn.
        public void AnswerWithPicture(GraphicsDevice Device)
        {
            SceneViewAnswer ViewAnswer = OpenedPanel.GetAnswer();
            if (ViewAnswer.State == SceneViewAnswer.States.Shown)
            {
                Rectangle Pane = OpenedPanel.GetPane();
                Picture.SetSize(Pane.Width, Pane.Height);
                Device.GetBackBufferData(Pane, Picture.ArrayPixel, 0, Pane.Width * Pane.Height);
            }

            SceneViewReply Reply = new SceneViewReply(WaitingRequest, ViewAnswer, Picture);
            Task.Run(Reply.Send);
            WaitingRequest = null;
        }

        public void Stop()
        {
            if (WaitingRequest != null)
            {
                WaitingRequest.Response.Abort();
                WaitingRequest = null;
            }
        }
    }
}
