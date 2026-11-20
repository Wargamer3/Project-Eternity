using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LifeSimModelLighting
    {
        public const string ShaderAsset = "Life Sim/Shaders/LifeSimModel";
        public static ModelLight World => new ModelLight
        {
            Ambient = SkyDraw.SkyAmbient,
            Direction = new Vector4(SkyDraw.KeyDirection, 0),
            Color = SkyDraw.KeyColor,
            FillDirection = SkyDraw.FillDirection,
            FillColor = SkyDraw.FillColor,
        };

        public static ModelLight FbxWorld
        {
            get
            {
                ModelLight WorldLight = World;
                WorldLight.Emissive = new Vector3(0.06f);
                return WorldLight;
            }
        }

        // Current Life Sim character presentation: white light from the front.
        public static ModelLight Character => new ModelLight
        {
            Ambient = new Vector3(0.3f),
            Direction = new Vector4(0.0349f, -0.0349f, 0.9988f, 1f),
            Color = new Vector3(1.35f),
        };

        // Current Life Sim placed-model presentation; retained values from the earlier borrowed map preset.
        public static ModelLight Environment => new ModelLight
        {
            Ambient = new Vector3(0.27313f, 0.32163f, 0.38028f),
            Direction = new Vector4(-0.45097f, 0.66687f, 0.59322f, 1f),
            Color = new Vector3(1.08834f, 1.0853f, 0.94626f),
        };
    }
}
