using System;
using System.Collections.Generic;

namespace ProjectEternity.Core.Online
{
    public unsafe class OnlineConnectionDummy : IOnlineConnection
    {
        public string IP => string.Empty;

        public string ID { get; set; }
        public string Name { get; set; }
        public bool IsGameReady { get; set; }

        public object ExtraInformation { get; set; }

        public RoleManager Roles { get; set; }

        public OnlineConnectionDummy()
        {
            Roles = new RoleManager();
        }

        public void AddOrReplaceScripts(Dictionary<string, OnlineScript> DicNewScript)
        {
        }

        public void Send(OnlineScript ScriptToSend)
        {
        }

        public void SendWriteBuffer(OnlineWriter BroadcastWriteBuffer)
        {
        }

        public void Close()
        {
        }

        public List<OnlineScript> ExecuteReceivedScripts()
        {
            return new List<OnlineScript>();
        }

        public void WaitForReceivedScripts(int MaximumWaitInMilliseconds)
        {
        }

        public IOnlineConnection ReOpen()
        {
            return this;
        }

        public bool IsConnected()
        {
            return true;
        }

        public bool HasLeftServer()
        {
            return false;
        }

        public override string ToString()
        {
            return IP;
        }
    }
}
