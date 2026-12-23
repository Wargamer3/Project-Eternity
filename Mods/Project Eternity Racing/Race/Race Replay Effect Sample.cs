using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Where an effect was at a time of the race, in simulation space, and whether its system was still emitting.
    /// </summary>
    public class RaceReplayEffectSample
    {
        public readonly float Time;
        public readonly Matrix Placement;
        public readonly bool IsActive;

        public RaceReplayEffectSample(float Time, Matrix Placement, bool IsActive)
        {
            this.Time = Time;
            this.Placement = Placement;
            this.IsActive = IsActive;
        }

        public RaceReplayEffectSample(BinaryReader BR)
        {
            Time = BR.ReadSingle();
            Matrix ReadPlacement = Matrix.Identity;
            ReadPlacement.M11 = BR.ReadSingle();
            ReadPlacement.M12 = BR.ReadSingle();
            ReadPlacement.M13 = BR.ReadSingle();
            ReadPlacement.M21 = BR.ReadSingle();
            ReadPlacement.M22 = BR.ReadSingle();
            ReadPlacement.M23 = BR.ReadSingle();
            ReadPlacement.M31 = BR.ReadSingle();
            ReadPlacement.M32 = BR.ReadSingle();
            ReadPlacement.M33 = BR.ReadSingle();
            ReadPlacement.M41 = BR.ReadSingle();
            ReadPlacement.M42 = BR.ReadSingle();
            ReadPlacement.M43 = BR.ReadSingle();
            Placement = ReadPlacement;
            IsActive = BR.ReadBoolean();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Time);
            BW.Write(Placement.M11);
            BW.Write(Placement.M12);
            BW.Write(Placement.M13);
            BW.Write(Placement.M21);
            BW.Write(Placement.M22);
            BW.Write(Placement.M23);
            BW.Write(Placement.M31);
            BW.Write(Placement.M32);
            BW.Write(Placement.M33);
            BW.Write(Placement.M41);
            BW.Write(Placement.M42);
            BW.Write(Placement.M43);
            BW.Write(IsActive);
        }
    }
}
