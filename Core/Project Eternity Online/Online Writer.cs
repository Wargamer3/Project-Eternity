using System;

namespace ProjectEternity.Core.Online
{
    public class OnlineWriter : ByteWriter
    {
        public void WriteScript(OnlineScript ScriptToWrite)
        {
            ScriptToWrite.Write(this);
        }
    }
}
