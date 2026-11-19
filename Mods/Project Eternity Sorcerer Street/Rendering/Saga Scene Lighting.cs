using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;
namespace ProjectEternity.GameScreens.SorcererStreetScreen.Rendering
{
    public static class SagaSceneLighting
    {
        // Shader constants captured with RenderDoc from Alcyon (DATA02_0035) in Xenia:
        // litAmb = c25, litVec[0] = c12, litCol[0] = c14; the second light and point lights were black.
        public static SceneLighting Alcyon { get; }
        // Captured from the Story Character Selection screen (npc_014, world matrix = identity): a white light
        // from the model's front, brighter than the map lights, so lit faces saturate.
        public static SceneLighting CharacterSelection { get; }
        public static SceneLighting Default => Alcyon;

        static SagaSceneLighting()
        {
            Alcyon = new SceneLighting
            {
                Ambient = new Vector3(0.27313f, 0.32163f, 0.38028f),
                LightDirections = new[] { new Vector4(-0.45097f, 0.66687f, 0.59322f, 1f) },
                LightColors = new[] { new Vector3(1.08834f, 1.0853f, 0.94626f) },
            };
            CharacterSelection = new SceneLighting
            {
                Ambient = new Vector3(0.3f),
                LightDirections = new[] { new Vector4(0.0349f, -0.0349f, 0.9988f, 1f) },
                LightColors = new[] { new Vector3(1.35f) },
            };
        }


    }
}
