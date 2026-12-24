using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The lights a scene of the scene editor sets on the game (_SET_LIGHT, _SET_AMBIENT), by the lighting group of its light keys, where a colour
    /// of 1 leaves a model as it is. "Map" is the light of the map and of the characters: the ambient, then the first two lights as the main and
    /// the fill one; "Map 2" the third and the fourth. A key turned off gives the map its own light back. A group with the name of a character is
    /// the light added to that character alone, its ambient.
    /// </summary>
    public class EditedSceneLights
    {
        private const string MapGroup = "Map";
        private const string SecondMapGroup = "Map 2";
        private const float FullLight = 128f;
        private const int SecondGroupLight = 2;

        private readonly List<SceneLight> ListLight;
        private readonly DungeonLighting DrawnLighting;

        public EditedSceneLights()
        {
            ListLight = new List<SceneLight>();
            DrawnLighting = new DungeonLighting();
        }

        public void ReadCues(List<SceneLight> ListPlayedLight)
        {
            ListLight.Clear();
            ListLight.AddRange(ListPlayedLight);
        }

        /// <summary>
        /// The light of the map and of the characters on a frame of the scene: MapLighting itself while no key changes it.
        /// </summary>
        public DungeonLighting GetLighting(DungeonLighting MapLighting, int Frame)
        {
            SceneLight FirstLight = GetLight(MapGroup, Frame);
            if (FirstLight == null)
            {
                return MapLighting;
            }

            DrawnLighting.CopyFrom(MapLighting);
            DrawnLighting.Ambient = ReadColor(FirstLight.Ambient);
            SetLights(FirstLight, 0);
            SceneLight SecondLight = GetLight(SecondMapGroup, Frame);
            if (SecondLight == null)
            {
                SecondLight = new SceneLight();
                SecondLight.Color = string.Empty;
                SecondLight.FillColor = string.Empty;
            }

            SetLights(SecondLight, SecondGroupLight);
            return DrawnLighting;
        }

        /// <summary>
        /// The light added to a character on a frame of the scene: OwnLight, that of its World Name, without a key. The keys of the map's groups light
        /// every model already, so a model with one of their names, such as the map itself in the preview, takes nothing more from them.
        /// </summary>
        public Vector3 GetAddedLight(string ModelName, Vector3 OwnLight, int Frame)
        {
            if (ModelName == MapGroup || ModelName == SecondMapGroup)
            {
                return OwnLight;
            }

            SceneLight ActiveLight = GetLight(ModelName, Frame);
            if (ActiveLight == null)
            {
                return OwnLight;
            }

            return ReadColor(ActiveLight.Ambient);
        }

        /// <summary>
        /// The key of a group reached on a frame, null for none or one turned off.
        /// </summary>
        private SceneLight GetLight(string LightingGroup, int Frame)
        {
            SceneLight FoundLight = null;
            foreach (SceneLight ActiveLight in ListLight)
            {
                if (ActiveLight.LightingGroup == LightingGroup && ActiveLight.Frame <= Frame && (FoundLight == null || ActiveLight.Frame >= FoundLight.Frame))
                {
                    FoundLight = ActiveLight;
                }
            }

            if (FoundLight != null && !FoundLight.Enabled)
            {
                return null;
            }

            return FoundLight;
        }

        private void SetLights(SceneLight ActiveLight, int FirstLight)
        {
            DrawnLighting.ArrayLightDirection[FirstLight] = CinematicScene.ReadVector(ActiveLight.Direction, Vector3.Zero);
            DrawnLighting.ArrayLightColor[FirstLight] = ReadColor(ActiveLight.Color);
            DrawnLighting.ArrayLightDirection[FirstLight + 1] = CinematicScene.ReadVector(ActiveLight.FillDirection, Vector3.Zero);
            DrawnLighting.ArrayLightColor[FirstLight + 1] = ReadColor(ActiveLight.FillColor);
        }

        private static Vector3 ReadColor(string LightColor)
        {
            return CinematicScene.ReadVector(LightColor, Vector3.Zero) * FullLight;
        }
    }
}
