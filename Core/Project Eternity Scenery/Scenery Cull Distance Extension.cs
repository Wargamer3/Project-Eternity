using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_cull_distance extension of a glTF node: the component's "cullDistance" as set, and the "cachedCullDistance" it is drawn with,
    /// which a cull distance volume may have lowered. Past the cached distance from the view to the center of its bounds the node is not drawn;
    /// 0 never culls it. A node without the extension is never culled.
    /// </summary>
    public sealed class SceneryCullDistanceExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_cull_distance";

        public SceneryCullDistanceExtension(Node ParentNode)
        {
        }

        /// <summary>
        /// The distance the node is drawn up to, 0 when it is always drawn.
        /// </summary>
        public static float GetMaxDrawDistance(Node SceneNode)
        {
            SceneryCullDistanceExtension CullDistanceExtension = SceneNode.GetExtension<SceneryCullDistanceExtension>();
            if (CullDistanceExtension == null)
            {
                return 0f;
            }

            return CullDistanceExtension.Content["cachedCullDistance"].GetValue<float>();
        }
    }
}
