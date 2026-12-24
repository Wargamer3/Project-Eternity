using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Answers the Scene Workbench, which asks the open game to show the scene it edits. It only listens to programs of this computer.
    /// A request is taken in the update of the game and answered at the end of its draw.
    /// </summary>
    public sealed class WorkbenchLink
    {
        private readonly SceneViewPicture Picture;
        // Null while the link is closed.
        private HttpListener Listener;
        private Task<HttpListenerContext> NextRequest;
        // Null once it is answered.
        private HttpListenerContext WaitingRequest;
        private byte[] ArrayAskedByte;

        // The last request, even answered; null before the first one.
        public SceneViewRequest AskedView { get; private set; }
        // Whether the last request is word for word the one before it.
        public bool IsAskedAgain { get; private set; }
        public bool IsOpen => Listener != null;
        public bool IsWaiting => WaitingRequest != null;

        public WorkbenchLink()
        {
            Picture = new SceneViewPicture();
            ArrayAskedByte = Array.Empty<byte>();
        }

        /// <summary>
        /// Starts to listen, unless another game already does.
        /// </summary>
        public void Open()
        {
            foreach (IPEndPoint ListeningPoint in IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners())
            {
                if (ListeningPoint.Port == SceneViewRequest.GamePort)
                {
                    return;
                }
            }

            Listener = new HttpListener();
            Listener.Prefixes.Add("http://localhost:" + SceneViewRequest.GamePort + "/");
            // The workbench can close while a scene is loaded.
            Listener.IgnoreWriteExceptions = true;
            Listener.Start();
            NextRequest = Listener.GetContextAsync();
        }

        /// <summary>
        /// Takes the next request once the last one is answered.
        /// </summary>
        public void ReceiveRequest()
        {
            if (Listener == null || WaitingRequest != null || !NextRequest.IsCompleted)
            {
                return;
            }

            HttpListenerContext ReceivedRequest = NextRequest.Result;
            NextRequest = Listener.GetContextAsync();
            if (ReceivedRequest.Request.HttpMethod != "POST" || ReceivedRequest.Request.Url.AbsolutePath != SceneViewRequest.GamePath)
            {
                ReceivedRequest.Response.StatusCode = 404;
                ReceivedRequest.Response.Close();
                return;
            }

            using MemoryStream BodyStream = new MemoryStream();
            ReceivedRequest.Request.InputStream.CopyTo(BodyStream);
            byte[] ArrayReceivedByte = BodyStream.ToArray();
            IsAskedAgain = ArrayReceivedByte.AsSpan().SequenceEqual(ArrayAskedByte);
            ArrayAskedByte = ArrayReceivedByte;
            AskedView = new SceneViewRequest(ArrayReceivedByte);
            WaitingRequest = ReceivedRequest;
        }

        /// <summary>
        /// Answers without a picture: the scene can't be shown, or not yet.
        /// </summary>
        public void Answer(SceneViewAnswer.States State, string Message)
        {
            Send(new SceneViewAnswer(State, Message));
        }

        /// <summary>
        /// Answers with what is on the screen, once everything is drawn.
        /// </summary>
        public void AnswerWithScreen(SceneViewAnswer ViewAnswer, GraphicsDevice Device)
        {
            int Width = Device.PresentationParameters.BackBufferWidth;
            int Height = Device.PresentationParameters.BackBufferHeight;
            Picture.SetSize(Width, Height);
            Device.GetBackBufferData(null, Picture.ArrayPixel, 0, Width * Height);
            Send(ViewAnswer);
        }

        // Sent beside the game, so a frame only pays for the copy of the screen.
        private void Send(SceneViewAnswer ViewAnswer)
        {
            SceneViewReply Reply = new SceneViewReply(WaitingRequest, ViewAnswer, Picture);
            WaitingRequest = null;
            Task.Run(Reply.Send);
        }

        public void Close()
        {
            if (Listener == null)
            {
                return;
            }

            if (WaitingRequest != null)
            {
                WaitingRequest.Response.Abort();
                WaitingRequest = null;
            }

            Listener.Close();
            Listener = null;
        }
    }
}
