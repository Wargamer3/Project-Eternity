using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The open sea's colors, one set per world, saved in world.bin. The sea shows Shallow over a near bed, turns to Middle further
    // down and to Deep over the abyss. Clarity stretches the depths at which it turns, so a clear sea keeps its shallow color longer.
    public sealed class SeaColors
    {
        public enum Layers { Shallow, Middle, Deep }

        public const float LowestClarity = .25f;
        public const float HighestClarity = 4f;

        public Vector3 Shallow;
        public Vector3 Middle;
        public Vector3 Deep;
        public float Clarity;

        public SeaColors(SeaLooks Preset)
        {
            SetPreset(Preset);
        }

        public SeaColors(SeaColors Source)
        {
            CopyFrom(Source);
        }

        public void SetPreset(SeaLooks Preset)
        {
            switch (Preset)
            {
                case SeaLooks.Tropical:
                    Shallow = new Vector3(0.14f, 0.64f, 0.46f);
                    Middle = new Vector3(0.04f, 0.44f, 0.40f);
                    Deep = new Vector3(0.02f, 0.17f, 0.28f);
                    Clarity = 2.5f;
                    break;

                default:
                    Shallow = new Vector3(0.09f, 0.40f, 0.39f);
                    Middle = new Vector3(0.03f, 0.21f, 0.29f);
                    Deep = new Vector3(0.02f, 0.09f, 0.20f);
                    Clarity = 1f;
                    break;
            }
        }

        public Vector3 GetLayer(Layers Layer)
        {
            switch (Layer)
            {
                case Layers.Shallow:
                    return Shallow;

                case Layers.Middle:
                    return Middle;

                default:
                    return Deep;
            }
        }

        public void SetLayer(Layers Layer, Vector3 Color)
        {
            switch (Layer)
            {
                case Layers.Shallow:
                    Shallow = Color;
                    break;

                case Layers.Middle:
                    Middle = Color;
                    break;

                default:
                    Deep = Color;
                    break;
            }
        }

        public void CopyFrom(SeaColors Source)
        {
            Shallow = Source.Shallow;
            Middle = Source.Middle;
            Deep = Source.Deep;
            Clarity = Source.Clarity;
        }

        public bool IsSame(SeaColors Other)
        {
            return Shallow == Other.Shallow && Middle == Other.Middle && Deep == Other.Deep && Clarity == Other.Clarity;
        }

        public void Write(BinaryWriter BW)
        {
            WriteColor(BW, Shallow);
            WriteColor(BW, Middle);
            WriteColor(BW, Deep);
            BW.Write(Clarity);
        }

        public void Read(BinaryReader BR)
        {
            Shallow = ReadColor(BR);
            Middle = ReadColor(BR);
            Deep = ReadColor(BR);
            Clarity = BR.ReadSingle();
        }

        static void WriteColor(BinaryWriter BW, Vector3 Color)
        {
            BW.Write(Color.X);
            BW.Write(Color.Y);
            BW.Write(Color.Z);
        }

        static Vector3 ReadColor(BinaryReader BR)
        {
            float Red = BR.ReadSingle();
            float Green = BR.ReadSingle();
            float Blue = BR.ReadSingle();
            return new Vector3(Red, Green, Blue);
        }
    }
}
