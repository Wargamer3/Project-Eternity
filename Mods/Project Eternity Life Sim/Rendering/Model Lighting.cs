using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LifeSimModelLighting
    {
        public const string ShaderAsset = "Life Sim/Shaders/LifeSimModel";
        // The faint light a cave keeps with no lamp, so its shapes do not vanish. Height Triplanar.fx keeps the same for the dug ground.
        public const float CaveGloom = .001f;
        // How far the front light of the character presentation shines on a face turned toward it, its fourth part weighing too.
        private const float FrontShare = 0.70710678f;
        public static ModelLight World => new ModelLight
        {
            UseWorldNormals = true,
            Ambient = SkyDraw.SkyAmbient,
            Direction = new Vector4(SkyDraw.KeyDirection, 0),
            Color = SkyDraw.KeyColor,
            FillDirection = SkyDraw.FillDirection,
            FillColor = SkyDraw.FillColor,
        };

        // The light left to a model where the rock over it hides HiddenSky of the sky: the sky's, the fill's and the sun's dim alike.
        public static ModelLight UnderRock(ModelLight Light, float HiddenSky)
        {
            float Kept = GetShareUnderRock(HiddenSky);
            Light.Ambient *= Kept;
            Light.Color *= Kept;
            Light.FillColor *= Kept;
            return Light;
        }

        public static float GetShareUnderRock(float HiddenSky)
        {
            if (HiddenSky <= 0f)
            {
                return 1f;
            }

            return Math.Max(1f - HiddenSky, CaveGloom);
        }

        public static ModelLight ShownWorld
        {
            get
            {
                return GetShownLight(World);
            }
        }

        // The landmarks, trees, and terrain of FBX files, whose effect adds its lights as the screen shows them.
        public static ModelLight FbxWorld
        {
            get
            {
                return GetFbxLight(World);
            }
        }

        // Light for an effect that adds its lights as the screen shows them: right in the shade, and right again facing the sun.
        public static ModelLight GetShownLight(ModelLight Light)
        {
            Vector3 Shade = Light.Ambient + Light.FillColor;
            ModelLight ShownLight = Light;
            ShownLight.Ambient = ScreenLight.ToScreen(Light.Ambient);
            ShownLight.FillColor = ScreenLight.ToScreen(Shade) - ShownLight.Ambient;
            ShownLight.Color = ScreenLight.ToScreen(Shade + Light.Color) - ScreenLight.ToScreen(Shade);
            return ShownLight;
        }

        public static ModelLight GetFbxLight(ModelLight Light)
        {
            ModelLight FbxLight = GetShownLight(Light);
            FbxLight.Emissive = new Vector3(0.06f);
            return FbxLight;
        }

        // Current Life Sim character presentation: white light from the front.
        public static ModelLight Character => new ModelLight
        {
            Ambient = ScreenLight.FromScreen(new Vector3(0.3f)),
            Direction = new Vector4(0.0349f, -0.0349f, 0.9988f, 1f),
            Color = ScreenLight.GetLightOver(new Vector3(0.3f), new Vector3(1.35f * FrontShare)) / FrontShare,
        };

        // Current Life Sim placed-model presentation; retained values from the earlier borrowed map preset.
        public static ModelLight Environment => new ModelLight
        {
            Ambient = ScreenLight.FromScreen(new Vector3(0.27313f, 0.32163f, 0.38028f)),
            Direction = new Vector4(-0.45097f, 0.66687f, 0.59322f, 1f),
            Color = ScreenLight.GetLightOver(new Vector3(0.27313f, 0.32163f, 0.38028f), new Vector3(0.76957f, 0.76742f, 0.66911f)) / FrontShare,
        };
    }
}
