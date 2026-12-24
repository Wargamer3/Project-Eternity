using System.Net;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A /scene/picture request while the game gets the scene ready: which frame it asked for, and from where it looks.
    public sealed class RemoteScenePicture
    {
        private readonly RemoteControlServer Server;
        private readonly HttpListenerContext Request;
        private readonly SceneMoment Moment;
        // Null for the scene's own camera.
        private readonly SceneCameraPose Camera;

        public RemoteScenePicture(RemoteControlServer Server, HttpListenerContext Request, SceneMoment Moment, SceneCameraPose Camera)
        {
            this.Server = Server;
            this.Request = Request;
            this.Moment = Moment;
            this.Camera = Camera;
        }

        public void Refuse(string Refusal)
        {
            Server.WriteText(Request, 409, Refusal);
        }

        // False when the scene never reaches the frame.
        public bool Show(CinematicPlayback Playback)
        {
            Playback.FreeCamera = Camera;
            return Moment.Show(Playback);
        }

        // Answers with the next frame the game draws.
        public void Take()
        {
            Server.TakePicture(Request);
        }

        public bool IsTaken()
        {
            return !Server.IsTakingPicture(Request);
        }
    }
}
