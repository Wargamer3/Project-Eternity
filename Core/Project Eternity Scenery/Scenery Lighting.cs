using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The lights that reach the parts of a scenery without a light map. Each directional light gives its colour times the normal's cosine to it;
    /// the sky gives its upper colour times the square of (1 + up) / 2 and its lower colour times the square of (1 - up) / 2, up being the normal's Y.
    /// The point lights light what moves through the scenery; the scenery's own parts keep the light their light maps hold.
    /// </summary>
    public sealed class SceneryLighting
    {
        public readonly List<SceneryDirectionalLight> ListDirectionalLight;
        public readonly List<SceneryPointLight> ListPointLight;
        public readonly Vector3 SkyUpperColor;
        public readonly Vector3 SkyLowerColor;

        public SceneryLighting(List<SceneryDirectionalLight> ListDirectionalLight, List<SceneryPointLight> ListPointLight, Vector3 SkyUpperColor, Vector3 SkyLowerColor)
        {
            this.ListDirectionalLight = ListDirectionalLight;
            this.ListPointLight = ListPointLight;
            this.SkyUpperColor = SkyUpperColor;
            this.SkyLowerColor = SkyLowerColor;
        }
    }
}
