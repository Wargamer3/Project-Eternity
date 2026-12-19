namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// One event of an SQ sequence at its tick: a MIDI channel message (Data1 and Data2 are its data bytes, without the flag bit the game packs
    /// into the last one), a tempo change (Data1 is the microseconds per quarter note) or the end of the track.
    /// </summary>
    public class DarkCloudSequenceEvent
    {
        public enum EventKinds { NoteOff, NoteOn, KeyPressure, Controller, Program, ChannelPressure, PitchBend, Tempo, End }

        public readonly int Tick;
        public readonly EventKinds Kind;
        public readonly int Channel;
        public readonly int Data1;
        public readonly int Data2;

        public DarkCloudSequenceEvent(int Tick, EventKinds Kind, int Channel, int Data1, int Data2)
        {
            this.Tick = Tick;
            this.Kind = Kind;
            this.Channel = Channel;
            this.Data1 = Data1;
            this.Data2 = Data2;
        }
    }
}
