using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_particle_system extension of a glTF node: the node places "system", an index in its scene's PE_particle_systems, by its transform,
    /// which takes the component's Z-up space to the scene.
    /// </summary>
    public sealed class SceneryParticleSystemExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_particle_system";

        public SceneryParticleSystemExtension(Node ParentNode)
        {
        }
    }
}
