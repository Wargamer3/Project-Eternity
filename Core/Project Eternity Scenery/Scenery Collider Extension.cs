using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_collider extension of a glTF node: the node blocks rigid bodies with "shapeSet", an index in its scene's PE_collision, placed by
    /// the node's transform, and its contacts take "physicalMaterial", an index in the same extension. A "dynamic" collider belongs to an object
    /// the original simulates as a rigid body.
    /// </summary>
    public sealed class SceneryColliderExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_collider";

        public SceneryColliderExtension(Node ParentNode)
        {
        }
    }
}
