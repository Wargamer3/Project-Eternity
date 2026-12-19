using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of a town map's twelve light presets (the LIGHT_NO block of its mapinfo.cfg), one for each two hours of the clock from 10:00:
    /// the AMBIENT, LIGHT_C, FOG, BG_COL and BG_COL2 lines after the LIGHT_NO line. Colours are on the game's 0 to 255 scale, the light
    /// directions normalized as CommandLIGHT_C keeps them. A preset its cfg leaves out stays black, as the game's zeroed map info does.
    /// </summary>
    public class DungeonLightPreset
    {
        public readonly Vector3[] ArrayLightDirection;
        public readonly Vector3[] ArrayLightColor;
        public Vector3 Ambient;

        /// <summary>
        /// The FOG line: its two depths, its colour and its far and near amounts (MGSetFogParm's last two values).
        /// </summary>
        public float FogNear;
        public float FogFar;
        public Vector3 FogColor;
        public float FogFarAmount;
        public float FogNearAmount;

        /// <summary>
        /// BG_COL, the colour behind the map and at the top of the sky back; BG_COL2, the colour at its foot.
        /// </summary>
        public Vector3 BackgroundColor;
        public Vector3 BackgroundColor2;

        public DungeonLightPreset()
        {
            ArrayLightDirection = new Vector3[DungeonLighting.LightCount];
            ArrayLightColor = new Vector3[DungeonLighting.LightCount];
            Ambient = Vector3.Zero;
            FogNear = 0f;
            FogFar = 0f;
            FogColor = Vector3.Zero;
            FogFarAmount = 0f;
            FogNearAmount = 0f;
            BackgroundColor = Vector3.Zero;
            BackgroundColor2 = Vector3.Zero;
        }

        /// <summary>
        /// A LIGHT_C line: light 1 to 4, its direction normalized, and its colour.
        /// </summary>
        public void SetLight(int LightNumber, Vector3 Direction, Vector3 Color)
        {
            if (LightNumber < 1 || LightNumber > DungeonLighting.LightCount)
            {
                return;
            }

            if (Direction.LengthSquared() > 0f)
            {
                Direction.Normalize();
            }

            ArrayLightDirection[LightNumber - 1] = Direction;
            ArrayLightColor[LightNumber - 1] = Color;
        }
    }
}
