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

        /// <summary>
        /// The light is whole up to that distance and then fades with the square of the distance. 0 for one that fades evenly up to its radius.
        /// </summary>
        public readonly float FullDistance;

        public PointLight(Vector3 Position, Vector3 Color, float Radius)
            : this(Position, Color, Radius, 0f)
        {
        }

        public PointLight(Vector3 Position, Vector3 Color, float Radius, float FullDistance)
        {
            this.Position = Position;
            this.Color = Color;
            this.Radius = Radius;
            this.FullDistance = FullDistance;
        }

        public float GetFalloff(float Distance)
        {
            if (FullDistance > 0f)
            {
                float Level = FullDistance / Distance;
                return MathF.Min(1f, Level * Level);
            }

            return 1f - Distance / Radius;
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

        /// <summary>
        /// The most a lit colour can be, 1 being the texture's own colours. Above 1 the light brightens the texture; the CPU renderer stops at 1.
        /// </summary>
        public float BrightestLight { get; set; }

        /// <summary>
        /// The most the ambient light and the directional lights give without the point lights. At 1, a point light brightens what the other lights already show in full.
        /// </summary>
        public float BrightestDirectionalLight { get; set; }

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
            BrightestLight = 1f;
            BrightestDirectionalLight = float.MaxValue;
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
            Vector3 LitColor = Vector3.Min(UnlitColor * Light, new Vector3(BrightestDirectionalLight));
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

                    LitColor += UnlitColor * ActivePointLight.Color * (ActivePointLight.GetFalloff(Distance) * MathF.Max(0, Facing));
                }
            }

            return Vector3.Lerp(LitColor, UnlitColor, SelfIllumination);
        }
    }
}
