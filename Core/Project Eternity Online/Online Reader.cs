using System;

namespace ProjectEternity.Core.Online
{
    /// <summary>
    /// Reads the body of one received message, reading past its end fails instead of reaching the next message.
    /// </summary>
    //TODO: Make an OnlineReaderAndArchiver to allow replays
    public class OnlineReader : ByteReader
    {
        public OnlineReader(byte[] MessageBody)
            : base(MessageBody)
        {
        }
    }
}
