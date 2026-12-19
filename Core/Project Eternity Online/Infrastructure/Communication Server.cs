using System;
using System.Net;
using System.Threading;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ProjectEternity.Core.Online
{
    /// <summary>
    /// Handle communication between local clients or send communication higher to allow cross server communication.
    /// To avoid excessive cross server communication the clients in the communication servers should match the game servers.
    /// When a client sends a message it check if the receiver is on the server, if it's not it send it to its Server Manager that will send it to the proper Server
    /// </summary>
    public class CommunicationServer
    {
        public const string GlobalGroupID = "Global";

        public readonly IOnlineConnection Host;
        private readonly List<IOnlineConnection> ListPlayerConnection;
        private readonly Dictionary<string, byte[]> DicGlobalPlayerInfoByName;
        internal readonly Dictionary<string, IOnlineConnection> DicGlobalPlayerByID;

        public readonly List<IOnlineConnection> ListPlayerToRemove;

        public readonly Dictionary<string, CommunicationGroup> DicCommunicationGroup;

        public readonly List<string> ListGroupToRemove;

        public string IP;
        public int Port;

        public readonly ICommunicationDataManager Database;
        private readonly Dictionary<string, OnlineScript> DicOnlineScripts;
        private double DeltaTime = 1.0d / 60.0d;
        private double ElapsedTime = 0d;


        private TcpListener ClientsListener;

        private CancellationTokenSource CancelToken;

        private DateTimeOffset NextPlayerUpdateTime;

        public CommunicationServer(ICommunicationDataManager Database, Dictionary<string, OnlineScript> DicOnlineScripts)
        {
            ListPlayerConnection = new List<IOnlineConnection>();
            DicGlobalPlayerInfoByName = new Dictionary<string, byte[]>();
            DicGlobalPlayerByID = new Dictionary<string, IOnlineConnection>();
            ListPlayerToRemove = new List<IOnlineConnection>();
            DicCommunicationGroup = new Dictionary<string, CommunicationGroup>();
            ListGroupToRemove = new List<string>();
            DicCommunicationGroup.Add(GlobalGroupID, new CommunicationGroup(GlobalGroupID, true));

            NextPlayerUpdateTime = DateTimeOffset.Now;

            this.DicOnlineScripts = DicOnlineScripts;

            this.Database = Database;
        }

        private void WaitForConnections()
        {
            if (ClientsListener.Pending())
            {
                TcpClient ConnectingClient = ClientsListener.AcceptTcpClient();
                ConnectingClient.NoDelay = true;

                NetworkStream ClientStream = ConnectingClient.GetStream();

                IOnlineConnection NewConnection = new OnlineConnection(ConnectingClient, ClientStream, new Dictionary<string, OnlineScript>(DicOnlineScripts));
                OnClientConnected(NewConnection);
            }
        }

        private void Update()
        {
            while (!CancelToken.IsCancellationRequested)
            {
                Stopwatch gameTime = Stopwatch.StartNew();
                while (ElapsedTime >= DeltaTime)
                {
                    WaitForConnections();
                    UpdatePlayers();
                    ElapsedTime -= DeltaTime;
                }

                //Leave the core to other threads until the next tick instead of spinning.
                Thread.Sleep(1);

                gameTime.Stop();
                ElapsedTime += gameTime.Elapsed.TotalSeconds;
            }

            ClientsListener.Stop();
            ClientsListener = null;
        }

        public void UpdatePlayers()
        {
            lock (ListPlayerConnection)
            {
                foreach (IOnlineConnection ActivePlayer in ListPlayerConnection)
                {
                    if (!ActivePlayer.IsConnected())
                    {
                        if (ActivePlayer.HasLeftServer())
                        {
                            ListPlayerToRemove.Add(ActivePlayer);
                            Database.RemovePlayer(ActivePlayer);
                            ActivePlayer.Close();
                        }
                    }
                    else
                    {
                        ActivePlayer.ExecuteReceivedScripts();
                    }
                }

                Parallel.ForEach(DicCommunicationGroup.Values, (ActiveGroup, loopState) =>
                {
                    if (ActiveGroup.IsRunningSlow())
                    {
                        //Send Room to another Server
                    }

                    for (int P = ActiveGroup.ListGroupMember.Count - 1; P >= 0; --P)
                    {
                        IOnlineConnection ActivePlayer = ActiveGroup.ListGroupMember[P];

                        if (ListPlayerToRemove.Contains(ActivePlayer) || (!ActivePlayer.IsConnected() && ActivePlayer.HasLeftServer()))
                        {
                            string PlayerID = ActiveGroup.ListGroupMember[P].ID;
                            ActiveGroup.RemoveOnlinePlayer(P);

                            //The Global group lives as long as the server, every new client joins it.
                            if (ActiveGroup.ListGroupMember.Count == 0 && ActiveGroup.GroupID != GlobalGroupID)
                            {
                                lock (ListGroupToRemove)
                                {
                                    ListGroupToRemove.Add(ActiveGroup.GroupID);
                                }
                            }

                            ActivePlayer.Close();
                        }
                    }
                });

                while (ListPlayerToRemove.Count > 0)
                {
                    IOnlineConnection PlayerToRemove = ListPlayerToRemove[0];
                    ListPlayerConnection.Remove(PlayerToRemove);

                    //A client that closes before sending Identify has no ID and was never added to the dictionaries.
                    if (PlayerToRemove.ID != null)
                    {
                        DicGlobalPlayerInfoByName.Remove(PlayerToRemove.ID);
                        DicGlobalPlayerByID.Remove(PlayerToRemove.ID);
                    }

                    ListPlayerToRemove.RemoveAt(0);
                }
            }

            while (ListGroupToRemove.Count > 0)
            {
                DicCommunicationGroup.Remove(ListGroupToRemove[0]);

                ListGroupToRemove.RemoveAt(0);
            }

            if (DateTimeOffset.Now > NextPlayerUpdateTime)
            {
                NextPlayerUpdateTime = NextPlayerUpdateTime.AddSeconds(10);

                OnlineWriter PlayerListWriteBuffer = new OnlineWriter();
                PlayerListWriteBuffer.WriteScript(new PlayerListScriptServer(GetPlayerNames()));

                Parallel.ForEach(DicCommunicationGroup[GlobalGroupID].ListGroupMember, (ActiveMember, loopState) =>
                {
                    ActiveMember.SendWriteBuffer(PlayerListWriteBuffer);
                });
            }
        }

        public void StartListening(string PublicIP, int ClientsPort)
        {
            try
            {
                CancelToken = new CancellationTokenSource();

                IPEndPoint ListeningEndPointClient = new IPEndPoint(IPAddress.Any, ClientsPort);
                ClientsListener = new TcpListener(ListeningEndPointClient);
                ClientsListener.Start();

                this.IP = PublicIP;
                this.Port = ClientsPort;

                //A dedicated thread lets an exception stop the server visibly instead of being kept in an unobserved Task.
                Thread UpdateThread = new Thread(Update);
                UpdateThread.Name = "Update";
                UpdateThread.Start();
            }
            catch (Exception)
            {
                ClientsListener = null;
            }
        }

        public void StopListening()
        {
            CancelToken.Cancel();
        }

        public void OnClientConnected(IOnlineConnection NewClient)
        {
            lock (ListPlayerConnection)
            {
                ListPlayerConnection.Add(NewClient);
            }

            DicCommunicationGroup[GlobalGroupID].AddMember(NewClient);
        }

        public void SendGlobalMessage(ChatManager.ChatMessage NewMessage)
        {
            foreach (IOnlineConnection ActiveOnlinePlayer in DicGlobalPlayerByID.Values)
            {
                ActiveOnlinePlayer.Send(new ReceiveGlobalMessageScriptServer(NewMessage));
            }
        }

        public Dictionary<string, byte[]> GetPlayerNames()
        {
            Dictionary<string, byte[]> DicListPlayerName;

            lock (DicGlobalPlayerInfoByName)
            {
                DicListPlayerName = new Dictionary<string, byte[]>(DicGlobalPlayerInfoByName);
            }

            return DicListPlayerName;
        }

        public void Identify(IOnlineConnection NewClient, byte[] ClientInfo)
        {
            lock (DicGlobalPlayerInfoByName)
            {
                DicGlobalPlayerInfoByName.Add(NewClient.ID, ClientInfo);
            }

            lock (DicGlobalPlayerByID)
            {
                DicGlobalPlayerByID.Add(NewClient.ID, NewClient);
            }

            Database.UpdatePlayerCommunicationIP(NewClient.ID, IP, Port);

            NewClient.Send(new FriendListScriptServer(Database.GetFriendList(NewClient.ID)));
        }

        public void CreateOrJoinCommunicationGroup(string GroupID, bool SaveLogs, IOnlineConnection GroupCreator)
        {
            lock (DicCommunicationGroup)
            {
                if (!DicCommunicationGroup.ContainsKey(GroupID))
                {
                    CommunicationGroup NewGroup = new CommunicationGroup(GroupID, SaveLogs, GroupCreator);
                    DicCommunicationGroup.Add(GroupID, NewGroup);
                }
                else
                {
                    DicCommunicationGroup[GroupID].AddMember(GroupCreator);
                }
            }

            if (SaveLogs)
            {
                List<ChatManager.ChatMessage> ListOldMessages = Database.GetGroupMessages(GroupID);
                if (ListOldMessages.Count > 0)
                {
                    GroupCreator.Send(new MessageListGroupScriptServer(GroupID, ListOldMessages));
                }
            }
        }

        public void JoinCommunicationGroup(string GroupID, IOnlineConnection NewMember)
        {
            DicCommunicationGroup[GroupID].AddMember(NewMember);
        }

        public void LeaveCommunicationGroup(string GroupID, IOnlineConnection NewMember)
        {
            DicCommunicationGroup[GroupID].RemoveOnlinePlayer(NewMember);
        }

        public byte[] GetClientInfo(string ClientID)
        {
            return Database.GetClientInfo(ClientID);
        }

        public void AddFriend(IOnlineConnection Sender, string FriendID)
        {
            Database.AddFriend(Sender, FriendID);
        }
    }
}
