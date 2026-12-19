using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The particle parameter a distribution reads, as Unreal Engine 3's DistributionFloatParticleParameter and DistributionVectorParticleParameter
    /// take it: the value the system holds for the parameter's name, or the constant when it holds none, then for each axis by its mode:
    /// Normal maps the value clamped to MinInput..MaxInput onto MinOutput..MaxOutput, Absolute does so with its absolute value, Direct keeps it.
    /// A float distribution uses the X axis.
    /// </summary>
    public sealed class SceneryParticleParameterMapping
    {
        public enum Modes { Normal, Absolute, Direct }

        public readonly string Name;
        public readonly Modes[] ArrayMode;
        public readonly Vector3 MinInput;
        public readonly Vector3 MaxInput;
        public readonly Vector3 MinOutput;
        public readonly Vector3 MaxOutput;
        public readonly Vector3 Constant;

        public SceneryParticleParameterMapping(string Name, Modes[] ArrayMode, Vector3 MinInput, Vector3 MaxInput, Vector3 MinOutput, Vector3 MaxOutput, Vector3 Constant)
        {
            this.Name = Name;
            this.ArrayMode = ArrayMode;
            this.MinInput = MinInput;
            this.MaxInput = MaxInput;
            this.MinOutput = MinOutput;
            this.MaxOutput = MaxOutput;
            this.Constant = Constant;
        }

        public float GetFloat(SceneryParticleSystem ParentSystem)
        {
            return MapAxis(GetInput(ParentSystem).X, 0);
        }

        public Vector3 GetVector(SceneryParticleSystem ParentSystem)
        {
            Vector3 Input = GetInput(ParentSystem);
            return new Vector3(MapAxis(Input.X, 0), MapAxis(Input.Y, 1), MapAxis(Input.Z, 2));
        }

        private Vector3 GetInput(SceneryParticleSystem ParentSystem)
        {
            if (ParentSystem.HasParameter(Name))
            {
                return ParentSystem.GetParameter(Name);
            }

            return Constant;
        }

        private float MapAxis(float Value, int Axis)
        {
            if (ArrayMode[Axis] == Modes.Direct)
            {
                return Value;
            }

            if (ArrayMode[Axis] == Modes.Absolute)
            {
                Value = Math.Abs(Value);
            }

            float MinIn = GetAxis(MinInput, Axis);
            float MaxIn = GetAxis(MaxInput, Axis);
            float MinOut = GetAxis(MinOutput, Axis);
            float MaxOut = GetAxis(MaxOutput, Axis);
            float Gradient = 0f;
            if (MaxIn > MinIn)
            {
                Gradient = (MaxOut - MinOut) / (MaxIn - MinIn);
            }

            return MinOut + (Math.Clamp(Value, MinIn, MaxIn) - MinIn) * Gradient;
        }

        private static float GetAxis(Vector3 Value, int Axis)
        {
            switch (Axis)
            {
                case 0:
                    return Value.X;

                case 1:
                    return Value.Y;

                default:
                    return Value.Z;
            }
        }
    }
}
