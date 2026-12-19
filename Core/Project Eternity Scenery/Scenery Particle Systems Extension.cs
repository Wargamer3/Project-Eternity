using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_particle_systems extension of a glTF scene: the particle systems its nodes place, as Unreal Engine 3's ParticleSystem keeps them,
    /// each with its "warmupTime" and its sprite "emitters" in their order. An emitter holds its sprite settings, its "material" (an index of the
    /// glTF's materials, absent when it draws nothing), its "spawnRate" and "bursts", and its "modules" in their order, each with its "type".
    /// A distribution is kept as UE3 bakes it: its "operation", "valueCount", "elementCount", "chunkSize", "timeScale", "startTime" and "table".
    /// </summary>
    public sealed class SceneryParticleSystemsExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_particle_systems";

        public SceneryParticleSystemsExtension(Scene ParentScene)
        {
        }
    }
}
