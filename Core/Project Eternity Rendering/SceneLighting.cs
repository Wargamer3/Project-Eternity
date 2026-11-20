using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>Directional vertex lighting with an optional self-illumination contribution.</summary>
    public sealed class SceneLighting
    {
        public bool Enabled { get; init; } = true;
        public Vector3 Ambient { get; init; }
        public Vector4[] LightDirections { get; init; }
        public Vector3[] LightColors { get; init; }

        public static SceneLighting Unlit { get; }

        public static SceneLighting Default => Unlit;

        static SceneLighting()
        {
            Unlit = new SceneLighting { Enabled = false };
        }


        public SceneLighting()
        {
            LightDirections = Array.Empty<Vector4>();
            LightColors = Array.Empty<Vector3>();
        }


        internal Vector3 Apply(Vector3 UnlitColor, Vector3 Normal, float SelfIllumination, bool TwoSided = false)
        {
            if (!Enabled)
            {
                return UnlitColor;
            }
            Vector3 Light = Ambient;
            if (Normal.LengthSquared() > 0)
            {
                Normal.Normalize();
                for (int L = 0; L < LightDirections.Length && L < LightColors.Length; L++)
                {
                    Vector4 Direction = LightDirections[L];
                    if (Direction.LengthSquared() == 0)
                    {
                        continue;
                    }
                    Direction.Normalize();
                    float Facing = Normal.X * Direction.X + Normal.Y * Direction.Y + Normal.Z * Direction.Z;
                    // Flame cards are drawn from both sides, and their normals often point away from the preview lamp.
                    if (TwoSided)
                    {
                        Facing = MathF.Abs(Facing);
                    }
                    Light += LightColors[L] * MathF.Max(0, Facing);
                }
            }
            return Vector3.Lerp(UnlitColor * Light, UnlitColor, SelfIllumination);
        }
    }
}
