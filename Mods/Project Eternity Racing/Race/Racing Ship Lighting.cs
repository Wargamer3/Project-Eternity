using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The level's lights on a ship, in linear colours as the ship's effects light: the level's directional lights, and its point lights faded by
    /// their radius at the ship, each as a light from its direction; the three strongest light the ship. The ambient is the sky's light averaged
    /// over every way the ship's surfaces face, a third of its upper and lower colours. The craft selection, the podium and the race light their
    /// ships this way.
    /// </summary>
    public static class RacingShipLighting
    {
        private const int ShipLightCount = 3;

        /// <param name="SceneryShipLocation">The ship's place in the scenery's own coordinates.</param>
        public static ModelLight GetShipLight(SceneryLighting LevelLighting, Matrix SceneryToWorld, Vector3 SceneryShipLocation)
        {
            List<SceneryDirectionalLight> ListShipLight = new List<SceneryDirectionalLight>();
            foreach (SceneryDirectionalLight LevelLight in LevelLighting.ListDirectionalLight)
            {
                ListShipLight.Add(new SceneryDirectionalLight(Vector3.Normalize(Vector3.TransformNormal(LevelLight.Direction, SceneryToWorld)), LevelLight.Color));
            }

            foreach (SceneryPointLight LevelLight in LevelLighting.ListPointLight)
            {
                float Falloff = LevelLight.GetFalloff(SceneryShipLocation);
                if (Falloff > 0f)
                {
                    Vector3 LightDirection = Vector3.TransformNormal(LevelLight.Position - SceneryShipLocation, SceneryToWorld);
                    ListShipLight.Add(new SceneryDirectionalLight(Vector3.Normalize(LightDirection), LevelLight.Color * Falloff));
                }
            }

            List<SceneryDirectionalLight> ListStrongestLight = new List<SceneryDirectionalLight>();
            while (ListStrongestLight.Count < ShipLightCount && ListShipLight.Count > 0)
            {
                SceneryDirectionalLight StrongestLight = ListShipLight[0];
                foreach (SceneryDirectionalLight ComparedLight in ListShipLight)
                {
                    if (GetStrength(ComparedLight.Color) > GetStrength(StrongestLight.Color))
                    {
                        StrongestLight = ComparedLight;
                    }
                }

                ListShipLight.Remove(StrongestLight);
                ListStrongestLight.Add(StrongestLight);
            }

            while (ListStrongestLight.Count < ShipLightCount)
            {
                ListStrongestLight.Add(new SceneryDirectionalLight(Vector3.Up, Vector3.Zero));
            }

            ModelLight ShipLight = new ModelLight();
            ShipLight.Ambient = (LevelLighting.SkyUpperColor + LevelLighting.SkyLowerColor) / 3f;
            ShipLight.Direction = new Vector4(ListStrongestLight[0].Direction, 0f);
            ShipLight.Color = ListStrongestLight[0].Color;
            ShipLight.FillDirection = ListStrongestLight[1].Direction;
            ShipLight.FillColor = ListStrongestLight[1].Color;
            ShipLight.SecondFillDirection = ListStrongestLight[2].Direction;
            ShipLight.SecondFillColor = ListStrongestLight[2].Color;
            return ShipLight;
        }

        private static float GetStrength(Vector3 LightColor)
        {
            return LightColor.X + LightColor.Y + LightColor.Z;
        }
    }
}
