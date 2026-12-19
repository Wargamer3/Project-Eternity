using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Rendering
{
    public readonly struct PointLight
    {
        public readonly Vector3 Position;
        public readonly Vector3 Color;
        public readonly float Radius;

        public PointLight(Vector3 Position, Vector3 Color, float Radius)
        {
            this.Position = Position;
            this.Color = Color;
            this.Radius = Radius;
        }
    }

    /// <summary>Vertex lighting with an optional self-illumination contribution.</summary>
    public sealed class SceneLighting
    {
        public bool Enabled { get; set; } = true;
        public Vector3 Ambient { get; set; }
        public Vector4[] LightDirections { get; set; }
        public Vector3[] LightColors { get; set; }
        public readonly List<PointLight> ListPointLight;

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
            ListPointLight = new List<PointLight>();
        }


        internal Vector3 Apply(Vector3 UnlitColor, Vector3 Normal, float SelfIllumination, bool TwoSided, Vector3 WorldPosition, Vector3 WorldNormal)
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
            if (WorldNormal != Vector3.Zero)
            {
                WorldNormal.Normalize();
                foreach (PointLight ActivePointLight in ListPointLight)
                {
                    Vector3 DirectionToLight = ActivePointLight.Position - WorldPosition;
                    float Distance = DirectionToLight.Length();
                    if (Distance == 0 || Distance >= ActivePointLight.Radius)
                    {
                        continue;
                    }

                    float Facing = Vector3.Dot(WorldNormal, DirectionToLight / Distance);
                    if (TwoSided)
                    {
                        Facing = MathF.Abs(Facing);
                    }

                    float Falloff = 1 - Distance / ActivePointLight.Radius;
                    Light += ActivePointLight.Color * (Falloff * MathF.Max(0, Facing));
                }
            }

            return Vector3.Lerp(UnlitColor * Light, UnlitColor, SelfIllumination);
        }
    }
}
