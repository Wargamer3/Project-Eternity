using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The post-process a scenery offers, as its PE_post_process keeps it: named states and named values, which the game blends by its own rules,
    /// and MapScale, which multiplies the result, or null when the scenery has no entry of its own.
    /// </summary>
    public sealed class SceneryPostProcessSettings
    {
        public readonly Dictionary<string, SceneryPostProcess> DicPostProcessByState;
        public readonly Dictionary<string, float> DicValueByName;
        public readonly SceneryPostProcessScale MapScale;

        public SceneryPostProcessSettings(SceneryPostProcessScale MapScale)
        {
            DicPostProcessByState = new Dictionary<string, SceneryPostProcess>();
            DicValueByName = new Dictionary<string, float>();
            this.MapScale = MapScale;
        }
    }
}
