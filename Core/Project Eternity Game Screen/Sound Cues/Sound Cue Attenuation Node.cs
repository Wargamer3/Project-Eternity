using System;
using System.IO;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Fades the sound with the listener's distance, as Fatal Inertia's SoundNodeAttenuation does, and places it around the listener when it is spatialized.
    /// Inside MinRadius the volume is whole and from MaxRadius on it is silent; in between DistanceModel gives the share kept.
    /// The high frequencies fade linearly between LowPassMinRadius and LowPassMaxRadius, whatever the model.
    /// </summary>
    public class SoundCueAttenuationNode : SoundCueNode
    {
        public enum DistanceModels : byte { Linear, Logarithmic, Inverse, LogReverse, NaturalSound }

        /// <summary>
        /// The logarithmic model's scale when MinRadius is 0.
        /// </summary>
        public const float LogarithmicScaleWithoutMinRadius = 0.25f;

        public readonly DistanceModels DistanceModel;
        public readonly bool IsAttenuated;
        public readonly bool IsSpatialized;
        public readonly float AttenuationAtMax;
        public readonly SoundCueValue MinRadius;
        public readonly SoundCueValue MaxRadius;
        public readonly bool IsLowPassFiltered;
        public readonly SoundCueValue LowPassMinRadius;
        public readonly SoundCueValue LowPassMaxRadius;

        public SoundCueAttenuationNode(BinaryReader BR)
        {
            DistanceModel = (DistanceModels)BR.ReadByte();
            IsAttenuated = BR.ReadBoolean();
            IsSpatialized = BR.ReadBoolean();
            AttenuationAtMax = BR.ReadSingle();
            MinRadius = new SoundCueValue(BR);
            MaxRadius = new SoundCueValue(BR);
            IsLowPassFiltered = BR.ReadBoolean();
            LowPassMinRadius = new SoundCueValue(BR);
            LowPassMaxRadius = new SoundCueValue(BR);
        }

        public override SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound)
        {
            return new SoundCueAttenuationPlayback(ActiveSound, this);
        }

        /// <summary>
        /// The share of the volume kept at Distance from the listener, between the radii drawn for the sound.
        /// </summary>
        public float GetAttenuation(float Distance, float UsedMinRadius, float UsedMaxRadius)
        {
            if (Distance >= UsedMaxRadius)
            {
                return 0f;
            }

            if (Distance <= UsedMinRadius)
            {
                return 1f;
            }

            float LogarithmicScale = LogarithmicScaleWithoutMinRadius;
            if (UsedMinRadius != 0f)
            {
                LogarithmicScale = -1f / (float)Math.Log(UsedMinRadius / UsedMaxRadius);
            }

            switch (DistanceModel)
            {
                case DistanceModels.Logarithmic:
                    return Math.Min(1f, -LogarithmicScale * (float)Math.Log(Distance / UsedMaxRadius));

                case DistanceModels.Inverse:
                    float InverseScale = 1f;
                    if (UsedMinRadius != 0f)
                    {
                        InverseScale = UsedMaxRadius / UsedMinRadius;
                    }

                    return Math.Min(1f, 0.02f / (Distance / UsedMaxRadius) * InverseScale);

                case DistanceModels.LogReverse:
                    return Math.Max(0f, 1f - LogarithmicScale * (float)Math.Log(1f / (1f - Distance / UsedMaxRadius)));

                case DistanceModels.NaturalSound:
                    return (float)Math.Pow(10, 0.05f * AttenuationAtMax * (Distance - UsedMinRadius) / (UsedMaxRadius - UsedMinRadius));

                default:
                    return 1f - (Distance - UsedMinRadius) / (UsedMaxRadius - UsedMinRadius);
            }
        }

        /// <summary>
        /// The share of the high frequencies kept at Distance from the listener.
        /// </summary>
        public float GetHighFrequencyGain(float Distance, float UsedMinRadius, float UsedMaxRadius)
        {
            if (Distance >= UsedMaxRadius)
            {
                return 0f;
            }

            if (Distance <= UsedMinRadius)
            {
                return 1f;
            }

            return 1f - (Distance - UsedMinRadius) / (UsedMaxRadius - UsedMinRadius);
        }
    }
}
