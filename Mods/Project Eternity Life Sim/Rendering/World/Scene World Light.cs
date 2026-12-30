using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The light a scene gives to the scenery and the sky while it draws the world: its first direction is the sun, with its shadows and its shafts, and its ambient is the light of the
    /// sky, down to a real black. The lamps of the world stay on as the hour has them.
    /// </summary>
    public static class SceneWorldLight
    {
        // A light of the scene player lights a surface that faces it with this share of its color.
        private const float FacingShare = 0.70710678f;
        // The light a clear sky gives by day, for the sky of a scene to be as bright as what it sheds.
        private static readonly Vector3 ClearSkyAmbient = new Vector3(0.36f, 0.39f, 0.45f);
        // The strengths under which it is night, and over which it is day. The light of the sky tells them apart more than the one of the sun or the moon.
        private const float NightStrength = 0.9f;
        private const float DayStrength = 1.2f;
        private const float SkyWeight = 5f;
        // Under this strength, a scene is black.
        private const float BlackStrength = 0.01f;
        // How far under the horizon the sun of a moonlit scene is.
        private const float SunkenHeight = -0.1f;
        // The lights placed at a point: where, and how far they reach in W, in what the pane being drawn shows.
        public static readonly List<Vector4> ListLamp;
        public static readonly List<Vector3> ListLampColor;
        private static SceneLighting Lighting;

        static SceneWorldLight()
        {
            ListLamp = new List<Vector4>();
            ListLampColor = new List<Vector3>();
            Lighting = SceneLighting.Unlit;
        }

        // RenderWorld: from the scene to what the pane being drawn shows.
        public static void Show(SceneLighting ShownLighting, Matrix RenderWorld)
        {
            Lighting = ShownLighting;
            foreach (PointLight Lamp in ShownLighting.ListPointLight)
            {
                ListLamp.Add(new Vector4(Vector3.Transform(Lamp.Position, RenderWorld), Lamp.Radius));
                ListLampColor.Add(Lamp.Color);
            }
        }

        public static void Hide()
        {
            Lighting = SceneLighting.Unlit;
            ListLamp.Clear();
            ListLampColor.Clear();
        }

        // Puts the light of the scene over the one the sky just took from the hour and the weather.
        public static void Apply()
        {
            if (!Lighting.Enabled || Lighting.LightDirections.Length == 0)
            {
                return;
            }

            Vector3 Key = GetDirection(Lighting.LightDirections[0]);
            // A scene gives its lights as the screen adds them: what faces them keeps the brightness that was chosen, and what lies in the shade too.
            SkyDraw.KeyTint = Lighting.LightColors[0] * FacingShare;
            SkyDraw.KeyColor = ScreenLight.GetLightOver(Lighting.Ambient, SkyDraw.KeyTint);
            SkyDraw.KeyDirection = Key;
            // The sun goes under the horizon as the light dims, and the lamps, which the day drowns, get their strength back. The shaders then take the light of the night, which comes
            // from the same side.
            float Strength = GetStrength(SkyDraw.KeyTint) + GetStrength(Lighting.Ambient) * SkyWeight;
            float SunShare = MathHelper.Clamp((Strength - NightStrength) / (DayStrength - NightStrength), 0f, 1f);
            if (Strength < BlackStrength && ListLamp.Count == 0)
            {
                // Nothing shines, not even the stars, which only show once the sun is down.
                SunShare = 1f;
            }

            Vector3 SunkenSun = new Vector3(Key.X, Math.Min(Key.Y, SunkenHeight), Key.Z);
            SkyDraw.SunDirection = Vector3.Normalize(Vector3.Lerp(SunkenSun, Key, SunShare));
            SkyDraw.NightKeyDirection = Key;
            SkyDraw.SunTint = SkyDraw.KeyTint * SunShare;
            SkyDraw.GroundShare = Vector3.One;
            SkyDraw.FillDirection = Vector3.Up;
            SkyDraw.FillColor = Vector3.Zero;
            if (Lighting.LightDirections.Length > 1)
            {
                SkyDraw.FillDirection = GetDirection(Lighting.LightDirections[1]);
                SkyDraw.FillColor = ScreenLight.GetLightOver(Lighting.Ambient, Lighting.LightColors[1] * FacingShare);
            }

            // The sky and its haze are those of a clear day, as bright and of the color of the light that comes from them, whatever the hour of the world.
            SkyDraw.SkyAmbient = ScreenLight.FromScreen(Lighting.Ambient);
            Vector3 ClearZenith;
            Vector3 ClearHorizon;
            SkyDraw.GetDayColors(WorldStream.Slot.SkyLook, out ClearZenith, out ClearHorizon);
            Vector3 SkyShare = Lighting.Ambient / ClearSkyAmbient;
            SkyDraw.ZenithColor = ClearZenith * SkyShare;
            SkyDraw.FogColor = ClearHorizon * SkyShare;
        }

        private static Vector3 GetDirection(Vector4 LightDirection)
        {
            Vector3 Direction = new Vector3(LightDirection.X, LightDirection.Y, LightDirection.Z);
            if (Direction.LengthSquared() == 0f)
            {
                return Vector3.Up;
            }

            return Vector3.Normalize(Direction);
        }

        private static float GetStrength(Vector3 Light)
        {
            return Math.Max(Light.X, Math.Max(Light.Y, Light.Z));
        }
    }
}
