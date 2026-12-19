using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_translucent_pass extension of a glTF node: the "pass", 0, 1 or 2, its blended materials are drawn in, before the passes
    /// of higher number and before the nodes without it, which are drawn together, deepest first.
    /// </summary>
    public sealed class SceneryTranslucentPassExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_translucent_pass";

        public SceneryTranslucentPassExtension(Node ParentNode)
        {
        }
    }
}
