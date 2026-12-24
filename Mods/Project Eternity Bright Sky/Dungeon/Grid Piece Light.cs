using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The light of its part turned into the space of a piece's model. The light set's colours go up to twice those of the pictures, as on the PS2.
    /// </summary>
    public class GridPieceLight
    {
        private const float BrightestLight = 255f / 128f;

        private readonly GridPartLight PartLight;
        public readonly SceneLighting Lighting;
        private Matrix LitWorld;
        private int LitVersion;

        public GridPieceLight(GridPartLight PartLight)
        {
            this.PartLight = PartLight;
            Lighting = new SceneLighting();
            Lighting.LightDirections = new Vector4[DungeonLighting.LightCount];
            Lighting.LightColors = new Vector3[DungeonLighting.LightCount];
            Lighting.BrightestLight = BrightestLight;
            LitWorld = Matrix.Identity;
            LitVersion = 0;
        }

        /// <summary>
        /// The light of the model placed at World.
        /// </summary>
        public void Update(Matrix World)
        {
            PartLight.Update();
            if (LitVersion == PartLight.Version && LitWorld == World)
            {
                return;
            }

            LitVersion = PartLight.Version;
            LitWorld = World;
            Matrix ToModel = Matrix.Invert(World);
            Lighting.Ambient = PartLight.Ambient;
            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                Vector3 Direction = Vector3.TransformNormal(PartLight.ArrayLightDirection[L], ToModel);
                if (Direction.LengthSquared() > 0f)
                {
                    Direction.Normalize();
                }

                Lighting.LightDirections[L] = new Vector4(Direction, 0f);
                Lighting.LightColors[L] = PartLight.ArrayLightColor[L];
            }

            Lighting.ListPointLight.Clear();
            Lighting.ListPointLight.AddRange(PartLight.ListPointLight);
        }
    }
}
