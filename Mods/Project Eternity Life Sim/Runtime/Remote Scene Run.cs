using System.Collections.Generic;
using System.Net;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A scene that a /scene/play request shows to the player. It answers the request once the scene starts or can't. It is only a look at the scene: no graph
    // does anything for its signals, and the character remembers neither the scene nor its answers.
    public sealed class RemoteSceneRun : SceneRun
    {
        private readonly RemoteControlServer Server;
        private readonly HttpListenerContext Request;

        public RemoteSceneRun(RemoteControlServer Server, HttpListenerContext Request, PlayerCharacter WatchingCharacter, string SceneName)
            : base(WatchingCharacter, SceneName)
        {
            this.Server = Server;
            this.Request = Request;
        }

        public override void Start()
        {
            Server.WriteText(Request, 200, SceneName + " plays for " + WatchingCharacter.Name + ".");
        }

        public override void GiveSignal(string SignalName)
        {
        }

        public override void RememberAnswer(SceneAnswer GivenAnswer, List<SceneAnswer> ListSceneAnswer)
        {
        }

        public override void End()
        {
        }

        public override void Refuse(string Refusal)
        {
            Server.WriteText(Request, 409, Refusal);
        }
    }
}
