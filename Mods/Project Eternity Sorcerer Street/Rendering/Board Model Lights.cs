using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen.Rendering
{
    /// <summary>
    /// The light on the models of a board. The scenery takes the light of the board and of the hour, the pieces keep their own, and both are lit by the fires of the scenery.
    /// </summary>
    public class BoardModelLights
    {
        // Next to a fire, a model is brighter than its painted colors.
        private const float BrightestFireLight = 3f;

        public readonly SceneLighting SceneryLighting;
        public readonly SceneLighting PieceLighting;

        public BoardModelLights()
        {
            SceneryLighting = new SceneLighting();
            SceneryLighting.BrightestLight = BrightestFireLight;
            SceneryLighting.BrightestDirectionalLight = 1f;

            PieceLighting = new SceneLighting();
            PieceLighting.BrightestLight = BrightestFireLight;
            PieceLighting.BrightestDirectionalLight = 1f;
            PieceLighting.Ambient = SorcererStreetModelLighting.CharacterSelection.Ambient;
            PieceLighting.LightDirections = SorcererStreetModelLighting.CharacterSelection.LightDirections;
            PieceLighting.LightColors = SorcererStreetModelLighting.CharacterSelection.LightColors;
        }

        /// <summary>
        /// The lights of the models move and flicker, so they are taken again at each update.
        /// </summary>
        public void RemoveModelLights()
        {
            SceneryLighting.ListPointLight.Clear();
            PieceLighting.ListPointLight.Clear();
        }

        public void AddModelLights(Animated3DModel LitModel, Matrix World)
        {
            LitModel.AddLights(SceneryLighting, World);
            LitModel.AddLights(PieceLighting, World);
        }
    }
}
