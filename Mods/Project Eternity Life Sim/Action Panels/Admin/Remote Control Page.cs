using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The world editor's Remote Control tab: starts and stops the server and lists the requests it logged, newest first.
    internal sealed class RemoteControlPage
    {
        readonly RemoteControlServer Server;
        // The log as the rows last listed it.
        int ListedLogRevision;

        internal RemoteControlPage(RemoteControlServer Server)
        {
            this.Server = Server;
        }

        internal void AddRows(List<string> ListRows, string Search)
        {
            ListedLogRevision = Server.LogRevision;
            for (int L = Server.ListLog.Count - 1; L >= 0; L--)
            {
                if (Server.ListLog[L].IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ListRows.Add(Server.ListLog[L]);
                }
            }
        }

        internal bool HasUnlistedLog()
        {
            return ListedLogRevision != Server.LogRevision;
        }

        internal bool IsRunning()
        {
            return Server.IsRunning();
        }

        internal void Activate(EditorControls Control)
        {
            switch (Control)
            {
                case EditorControls.ToggleRemoteControl:
                    if (Server.IsRunning())
                    {
                        Server.Stop();
                    }
                    else
                    {
                        Server.Start();
                    }
                    break;

                case EditorControls.ClearRemoteLog:
                    Server.ClearLog();
                    break;
            }
        }

        internal string GetDetails()
        {
            if (Server.IsRunning())
            {
                return "Running";
            }

            return "Stopped";
        }

        internal string GetLocation()
        {
            if (Server.IsRunning())
            {
                return "localhost:" + RemoteControlServer.Port;
            }

            return "";
        }

        internal string GetHint()
        {
            if (Server.IsRunning())
            {
                return "Requests stay logged here after you change tab or close the editor, until Stop.";
            }

            return "Start lets a tool on this computer read the game's state, pass timings and screenshots, and place characters and creatures for a fight.";
        }
    }
}
