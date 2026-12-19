using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class SnowDraw
    {
        // Wind carries the flakes at this share of its speed.
        const float Carry = 0.4f;

        // How much of the snow falls where the camera looks, from 0 to 1.
        public static float Snowfall(Camera3D Camera, NavMapGameManager World)
        {
            Vector3 Eye = Camera.CameraPosition3D;
            Outlook Sky = Forecast.Look(World, Eye.X, Eye.Z);
            return MathHelper.Lerp(Climate.Snowfall(Sky.Period), Climate.Snowfall(Sky.Dying), Sky.Strength);
        }

        public static void Draw(GraphicsDevice Device, Camera3D Camera, NavMapGameManager World)
        {
            float Snow = Snowfall(Camera, World);
            if (Snow <= 0f)
            {
                return;
            }

            Vector3 Drift = new Vector3(Climate.Now.Wind.X * Carry, 0f, Climate.Now.Wind.Y * Carry);
            PrecipitationParticles.Draw(Device, Camera, "Snow", Snow, Drift);
        }
    }
}
