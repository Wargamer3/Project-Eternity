using System;
using System.Diagnostics;

namespace ProjectEternity.Core.Online
{
    public abstract class OnlineScript
    {
        public readonly string Name;

        protected OnlineScript(string Name)
        {
            this.Name = Name;
        }

        public abstract OnlineScript Copy();
        protected internal abstract void Read(OnlineReader Sender);
        /// <summary>
        /// Execute code on every connected players
        /// </summary>
        protected internal abstract void Execute(IOnlineConnection ActivePlayer);
        protected abstract void DoWrite(OnlineWriter WriteBuffer);

        /// <summary>
        /// Write one message: its body length on 4 bytes, then the script name and the script data.
        /// </summary>
        internal void Write(OnlineWriter WriteBuffer)
        {
            int MessageStart = WriteBuffer.Length;
            WriteBuffer.AppendInt32(0);
            WriteBuffer.AppendString(Name);
            DoWrite(WriteBuffer);

            int MessageBodyLength = WriteBuffer.Length - MessageStart - 4;
            Debug.Assert(MessageBodyLength <= OnlineConnection.MaximumMessageSize, Name + " writes " + MessageBodyLength + " bytes, receivers refuse messages over " + OnlineConnection.MaximumMessageSize + " bytes.");
            WriteBuffer.ReplaceInt32(MessageStart, MessageBodyLength);
        }
    }
}
