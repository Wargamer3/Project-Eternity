using System.IO;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A mine's state at a time of the race, and the size and opacity of its blast while it explodes.
    /// </summary>
    public class RaceReplayMineSample
    {
        public readonly float Time;
        public readonly RaceTrackMine.MineStates State;
        public readonly float BlastRadius;
        public readonly float Opacity;

        public RaceReplayMineSample(float Time, RaceTrackMine.MineStates State, float BlastRadius, float Opacity)
        {
            this.Time = Time;
            this.State = State;
            this.BlastRadius = BlastRadius;
            this.Opacity = Opacity;
        }

        public RaceReplayMineSample(BinaryReader BR)
        {
            Time = BR.ReadSingle();
            State = (RaceTrackMine.MineStates)BR.ReadByte();
            BlastRadius = BR.ReadSingle();
            Opacity = BR.ReadSingle();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Time);
            BW.Write((byte)State);
            BW.Write(BlastRadius);
            BW.Write(Opacity);
        }
    }
}
