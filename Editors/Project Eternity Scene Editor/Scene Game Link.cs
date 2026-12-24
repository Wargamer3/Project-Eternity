using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The way to the open game: one request at a time, whose answer is read outside of the window's thread.
    /// </summary>
    public sealed class SceneGameLink : IDisposable
    {
        // A game that loads the models of a scene answers nothing meanwhile.
        private const int LongestAnswerSeconds = 15;

        private readonly HttpClient Client;
        private byte[] ArrayRequestByte;
        // Null while no request is on its way.
        private Task Exchange;
        // What came back from the last request; null when no game answered it.
        public SceneViewAnswer GameAnswer { get; private set; }
        // Only filled by an answer that shows the scene.
        public readonly SceneViewPicture Picture;

        public bool IsWaiting
        {
            get
            {
                return Exchange != null;
            }
        }

        public SceneGameLink()
        {
            Client = new HttpClient();
            Client.BaseAddress = new Uri("http://localhost:" + SceneViewRequest.GamePort);
            Client.Timeout = TimeSpan.FromSeconds(LongestAnswerSeconds);
            Picture = new SceneViewPicture();
        }

        public void Send(SceneViewRequest AskedView)
        {
            ArrayRequestByte = AskedView.Write();
            GameAnswer = null;
            Exchange = Task.Run(ReadAnswer);
        }

        /// <summary>
        /// Whether the request sent came to its end. The picture stays as it is until the next one is sent.
        /// </summary>
        public bool ReceiveAnswer()
        {
            if (Exchange == null || !Exchange.IsCompleted)
            {
                return false;
            }

            // The connection fails when no game is open or when it closes meanwhile: an answer read in part doesn't count.
            if (!Exchange.IsCompletedSuccessfully)
            {
                GameAnswer = null;
            }

            Exchange = null;
            return true;
        }

        private void ReadAnswer()
        {
            using HttpRequestMessage Request = new HttpRequestMessage(HttpMethod.Post, SceneViewRequest.GamePath);
            Request.Content = new ByteArrayContent(ArrayRequestByte);
            using HttpResponseMessage Response = Client.Send(Request, HttpCompletionOption.ResponseHeadersRead);
            // A game without this path answers that it doesn't have it.
            if (!Response.IsSuccessStatusCode)
            {
                return;
            }

            using BinaryReader BR = new BinaryReader(new BufferedStream(Response.Content.ReadAsStream()));
            GameAnswer = new SceneViewAnswer(BR);
            if (GameAnswer.State == SceneViewAnswer.States.Shown)
            {
                Picture.Read(BR);
            }
        }

        public void Dispose()
        {
            Client.Dispose();
        }
    }
}
