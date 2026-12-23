using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A parameter an effect was given at a time of the race: a system's parameter, or a material parameter of a system or of a mesh.
    /// </summary>
    public class RaceReplayEffectParameter
    {
        public readonly float Time;
        public readonly string Name;
        public readonly bool IsMaterial;
        public readonly Vector4 Value;

        public RaceReplayEffectParameter(float Time, string Name, bool IsMaterial, Vector4 Value)
        {
            this.Time = Time;
            this.Name = Name;
            this.IsMaterial = IsMaterial;
            this.Value = Value;
        }

        public RaceReplayEffectParameter(BinaryReader BR)
        {
            Time = BR.ReadSingle();
            Name = BR.ReadString();
            IsMaterial = BR.ReadBoolean();
            Value = new Vector4(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Time);
            BW.Write(Name);
            BW.Write(IsMaterial);
            BW.Write(Value.X);
            BW.Write(Value.Y);
            BW.Write(Value.Z);
            BW.Write(Value.W);
        }
    }
}
