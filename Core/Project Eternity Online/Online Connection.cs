using System;
using System.IO;
using System.Net;
using System.Threading;
using System.Diagnostics;
using System.Net.Sockets;
using System.Collections.Generic;

namespace ProjectEternity.Core.Online
{
    /// <summary>
    /// A receive thread splits the stream into messages and a send thread writes queued messages, so the game never waits on the network.
    /// Each message is its body length on 4 bytes followed by the body: the script name and the script data.
    /// Received messages are read and executed by the owner through ExecuteReceivedScripts, in the order they arrived.
    /// </summary>
    public class OnlineConnection : IOnlineConnection
    {
        public const int MaximumMessageSize = 1024 * 1024;
        //A client that stops reading is dropped once this much data waits to be sent to it.
        public const int MaximumPendingSendSize = 4 * MaximumMessageSize;
        private const double SecondsBeforeLeavingServer = 5;
        //A peer that vanished without closing (power loss, lost network) is detected after about 10 + 2 * 5 seconds.
        private const int KeepAliveIdleSeconds = 10;
        private const int KeepAliveIntervalSeconds = 2;
        private const int KeepAliveProbeCount = 5;

        private readonly TcpClient ActiveClient;
        private readonly NetworkStream ActiveStream;
        private readonly Dictionary<string, OnlineScript> DicOnlineScripts;
        private readonly string RemoteIP;

        //Also the lock for the closed state.
        private readonly List<byte[]> ListReceivedMessageBody;
        private readonly List<byte[]> ListMessageToSend;
        private int PendingSendSize;
        private bool IsClosing;
        private volatile bool IsClosed;
        private DateTimeOffset ClosedTime;

        private readonly Thread ReceiveThread;
        private readonly Thread SendThread;

        public string IP
        {
            get
            {
                return RemoteIP;
            }
        }

        public string ID { get; set; }
        public string Name { get; set; }
        public bool IsGameReady { get; set; }

        public object ExtraInformation { get; set; }

        public RoleManager Roles { get; set; }

        public OnlineConnection(TcpClient ActiveClient, NetworkStream ActiveStream, Dictionary<string, OnlineScript> DicOnlineScripts)
        {
            this.ActiveClient = ActiveClient;
            this.ActiveStream = ActiveStream;
            this.DicOnlineScripts = DicOnlineScripts;
            RemoteIP = ActiveClient.Client.RemoteEndPoint.ToString();

            ListReceivedMessageBody = new List<byte[]>();
            ListMessageToSend = new List<byte[]>();
            PendingSendSize = 0;
            IsClosing = false;
            IsClosed = false;
            Roles = new RoleManager();

            EnableKeepAlive();

            ReceiveThread = new Thread(ReceiveMessages);
            ReceiveThread.IsBackground = true;
            ReceiveThread.Name = "Online receive " + RemoteIP;

            SendThread = new Thread(SendMessages);
            SendThread.IsBackground = true;
            SendThread.Name = "Online send " + RemoteIP;

            ReceiveThread.Start();
            SendThread.Start();
        }

        private void EnableKeepAlive()
        {
            Socket ActiveSocket = ActiveClient.Client;
            ActiveSocket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
#if WINDOWS_UAP
            byte[] ArrayKeepAliveValue = new byte[12];
            BitConverter.GetBytes(1).CopyTo(ArrayKeepAliveValue, 0);
            BitConverter.GetBytes(KeepAliveIdleSeconds * 1000).CopyTo(ArrayKeepAliveValue, 4);
            BitConverter.GetBytes(KeepAliveIntervalSeconds * 1000).CopyTo(ArrayKeepAliveValue, 8);
            ActiveSocket.IOControl(IOControlCode.KeepAliveValues, ArrayKeepAliveValue, null);
#else
            ActiveSocket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, KeepAliveIdleSeconds);
            ActiveSocket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, KeepAliveIntervalSeconds);
            ActiveSocket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, KeepAliveProbeCount);
#endif
        }

        public void AddOrReplaceScripts(Dictionary<string, OnlineScript> DicNewScript)
        {
            foreach (KeyValuePair<string, OnlineScript> ActiveScript in DicNewScript)
            {
                if (!this.DicOnlineScripts.ContainsKey(ActiveScript.Key))
                {
                    this.DicOnlineScripts.Add(ActiveScript.Key, ActiveScript.Value);
                }
                else
                {
                    this.DicOnlineScripts[ActiveScript.Key] = ActiveScript.Value;
                }
            }
        }

        public void Send(OnlineScript ScriptToSend)
        {
            OnlineWriter MessageWriteBuffer = new OnlineWriter();
            ScriptToSend.Write(MessageWriteBuffer);
            QueueMessageToSend(MessageWriteBuffer.GetBytes());
        }

        /// <summary>
        /// Send scripts already written once for several connections.
        /// </summary>
        public void SendWriteBuffer(OnlineWriter BroadcastWriteBuffer)
        {
            QueueMessageToSend(BroadcastWriteBuffer.GetBytes());
        }

        private void QueueMessageToSend(byte[] ArrayMessage)
        {
            bool IsSendQueueFull = false;

            lock (ListMessageToSend)
            {
                //Nothing reaches a closed connection, the player already left.
                if (!IsClosing && !IsClosed)
                {
                    ListMessageToSend.Add(ArrayMessage);
                    PendingSendSize += ArrayMessage.Length;
                    IsSendQueueFull = PendingSendSize > MaximumPendingSendSize;
                    Monitor.PulseAll(ListMessageToSend);
                }
            }

            if (IsSendQueueFull)
            {
                Trace.TraceError(DateTimeOffset.Now + " - " + Name + " (" + RemoteIP + ") stopped reading, more than " + MaximumPendingSendSize + " bytes are waiting. Connection dropped.");
                Trace.Flush();
                Abort();
            }
        }

        private void SendMessages()
        {
            byte[] ArrayMessage = TakeNextMessageToSend();

            while (ArrayMessage.Length > 0 && WriteToStream(ArrayMessage))
            {
                ArrayMessage = TakeNextMessageToSend();
            }

            //Close was requested and every queued message is written, or the stream failed.
            Abort();
        }

        /// <summary>
        /// Wait for the next message to send. An empty array means the connection is closing with nothing left to send.
        /// </summary>
        private byte[] TakeNextMessageToSend()
        {
            lock (ListMessageToSend)
            {
                while (ListMessageToSend.Count == 0 && !IsClosing && !IsClosed)
                {
                    Monitor.Wait(ListMessageToSend);
                }

                if (ListMessageToSend.Count == 0 || IsClosed)
                {
                    return new byte[0];
                }

                byte[] ArrayMessage = ListMessageToSend[0];
                ListMessageToSend.RemoveAt(0);
                PendingSendSize -= ArrayMessage.Length;

                return ArrayMessage;
            }
        }

        private bool WriteToStream(byte[] ArrayMessage)
        {
            //The remote side closing or resetting the connection is normal, the connection is simply closed.
            try
            {
                ActiveStream.Write(ArrayMessage, 0, ArrayMessage.Length);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
        }

        private void ReceiveMessages()
        {
            byte[] ArrayMessageLength = new byte[4];

            while (ReadFromStream(ArrayMessageLength))
            {
                //Same big-endian order as ByteWriter.AppendInt32.
                int MessageBodyLength = (ArrayMessageLength[0] << 24) | (ArrayMessageLength[1] << 16) | (ArrayMessageLength[2] << 8) | ArrayMessageLength[3];

                if (MessageBodyLength <= 0 || MessageBodyLength > MaximumMessageSize)
                {
                    RejectReceivedData("announced a message of " + MessageBodyLength + " bytes, the limit is " + MaximumMessageSize + " bytes.");
                    return;
                }

                byte[] ArrayMessageBody = new byte[MessageBodyLength];

                if (!ReadFromStream(ArrayMessageBody))
                {
                    break;
                }

                lock (ListReceivedMessageBody)
                {
                    ListReceivedMessageBody.Add(ArrayMessageBody);
                    Monitor.PulseAll(ListReceivedMessageBody);
                }
            }

            Abort();
        }

        private bool ReadFromStream(byte[] ArrayDestination)
        {
            int TotalBytesRead = 0;

            while (TotalBytesRead < ArrayDestination.Length)
            {
                int BytesRead;

                //The remote side closing or resetting the connection is normal, the connection is simply closed.
                try
                {
                    BytesRead = ActiveStream.Read(ArrayDestination, TotalBytesRead, ArrayDestination.Length - TotalBytesRead);
                }
                catch (IOException)
                {
                    return false;
                }
                catch (ObjectDisposedException)
                {
                    return false;
                }

                if (BytesRead == 0)
                {
                    return false;
                }

                TotalBytesRead += BytesRead;
            }

            return true;
        }

        /// <summary>
        /// Read and execute every message received since the last call, in order. Returns the executed scripts.
        /// A Debug build fails on a bad message so it can be fixed, a Release build drops the sender and keeps running.
        /// </summary>
        public List<OnlineScript> ExecuteReceivedScripts()
        {
            List<OnlineScript> ListExecutedScript = new List<OnlineScript>();
            List<byte[]> ListMessageBody = TakeReceivedMessages();

            foreach (byte[] ArrayMessageBody in ListMessageBody)
            {
#if DEBUG
                bool IsMessageAccepted = ExecuteMessage(ArrayMessageBody, ListExecutedScript);
#else
                bool IsMessageAccepted;

                //A corrupted or hostile message must not stop the server, only its sender is dropped.
                try
                {
                    IsMessageAccepted = ExecuteMessage(ArrayMessageBody, ListExecutedScript);
                }
                catch (Exception ex)
                {
                    RejectReceivedData(ex.GetType().Name + " : " + ex.Message + Environment.NewLine + ex.StackTrace);
                    IsMessageAccepted = false;
                }
#endif

                if (!IsMessageAccepted)
                {
                    return ListExecutedScript;
                }
            }

            return ListExecutedScript;
        }

        private List<byte[]> TakeReceivedMessages()
        {
            lock (ListReceivedMessageBody)
            {
                List<byte[]> ListMessageBody = new List<byte[]>(ListReceivedMessageBody);
                ListReceivedMessageBody.Clear();

                return ListMessageBody;
            }
        }

        private bool ExecuteMessage(byte[] ArrayMessageBody, List<OnlineScript> ListExecutedScript)
        {
            OnlineReader MessageReader = new OnlineReader(ArrayMessageBody);
            string ScriptName = MessageReader.ReadString();
            OnlineScript ReceivedScript = DicOnlineScripts[ScriptName].Copy();

            ReceivedScript.Read(MessageReader);

            if (MessageReader.CanRead)
            {
                RejectReceivedData("sent " + ScriptName + " with unread bytes, its Read and DoWrite disagree.");
                return false;
            }

            ReceivedScript.Execute(this);
            ListExecutedScript.Add(ReceivedScript);

            return true;
        }

        private void RejectReceivedData(string Reason)
        {
            //Debug.Fail only exists in Debug builds and stops the program there.
            Debug.Fail(RemoteIP + " " + Reason);

            Trace.TraceError(DateTimeOffset.Now + " - " + Name + " (" + RemoteIP + ") " + Reason + " Connection dropped.");
            Trace.Flush();
            Abort();
        }

        /// <summary>
        /// Wait until a message arrives or the time runs out. Used by client loops instead of polling.
        /// </summary>
        public void WaitForReceivedScripts(int MaximumWaitInMilliseconds)
        {
            lock (ListReceivedMessageBody)
            {
                if (ListReceivedMessageBody.Count == 0)
                {
                    Monitor.Wait(ListReceivedMessageBody, MaximumWaitInMilliseconds);
                }
            }
        }

        /// <summary>
        /// Close once every queued message is sent.
        /// </summary>
        public void Close()
        {
            lock (ListMessageToSend)
            {
                IsClosing = true;
                Monitor.PulseAll(ListMessageToSend);
            }
        }

        /// <summary>
        /// Close now and drop the queued messages.
        /// </summary>
        private void Abort()
        {
            lock (ListReceivedMessageBody)
            {
                if (!IsClosed)
                {
                    ClosedTime = DateTimeOffset.Now;
                    IsClosed = true;
                }

                Monitor.PulseAll(ListReceivedMessageBody);
            }

            lock (ListMessageToSend)
            {
                Monitor.PulseAll(ListMessageToSend);
            }

            ActiveClient.Close();
        }

        public IOnlineConnection ReOpen()
        {
            string HostAddress = RemoteIP.Substring(0, RemoteIP.LastIndexOf(':')).Trim('[', ']');
            IPEndPoint HostEndPoint = new IPEndPoint(IPAddress.Parse(HostAddress), 2312);
            TcpClient UserClient = new TcpClient();
            UserClient.NoDelay = true;
            UserClient.Connect(HostEndPoint);

            // Get a client stream for reading and writing.
            NetworkStream HostStream = UserClient.GetStream();

            return new OnlineConnection(UserClient, HostStream, DicOnlineScripts);
        }

        public bool IsConnected()
        {
            return !IsClosed;
        }

        public bool HasLeftServer()
        {
            //ClosedTime is written before IsClosed, read IsClosed first.
            return IsClosed && DateTimeOffset.Now.Subtract(ClosedTime).TotalSeconds > SecondsBeforeLeavingServer;
        }

        public override string ToString()
        {
            return IP;
        }
    }
}
