using System.IO;
using System.Net;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A SceneViewAnswer and its picture on their way to the Scene Workbench. A game sends it on a worker thread, so a frame only pays for copying what it drew.
    /// </summary>
    public sealed class SceneViewReply
    {
        private readonly HttpListenerContext Request;
        private readonly SceneViewAnswer Answer;
        // Only sent with a scene that shows. The workbench asks nothing more before it has the whole reply, so the same picture serves for all of them.
        private readonly SceneViewPicture Picture;

        public SceneViewReply(HttpListenerContext Request, SceneViewAnswer Answer, SceneViewPicture Picture)
        {
            this.Request = Request;
            this.Answer = Answer;
            this.Picture = Picture;
        }

        public void Send()
        {
            using MemoryStream AnswerStream = new MemoryStream();
            using BinaryWriter AnswerWriter = new BinaryWriter(AnswerStream);
            Answer.Write(AnswerWriter);
            AnswerWriter.Flush();
            bool HasPicture = Answer.State == SceneViewAnswer.States.Shown;
            HttpListenerResponse Response = Request.Response;
            Response.ContentType = "application/octet-stream";
            Response.ContentLength64 = AnswerStream.Length;
            if (HasPicture)
            {
                Response.ContentLength64 += Picture.GetByteCount();
            }

            AnswerStream.WriteTo(Response.OutputStream);
            if (HasPicture)
            {
                using BinaryWriter PictureWriter = new BinaryWriter(Response.OutputStream);
                Picture.Write(PictureWriter);
            }

            Response.Close();
        }
    }
}
