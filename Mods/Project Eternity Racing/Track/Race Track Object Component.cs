using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A component the objects of a class draw or block rigid bodies with, read from the class's components in the scenery's PE_race_tracks: a mesh
    /// of the effects file named ObjectName, drawn unless hidden, which blocks rigid bodies with the effects file's shape set of its name when
    /// BlocksRigidBodies is set, or the effects file's particle system named ObjectName. A particle system the object turns on from one of its
    /// flags names it in ActivatingField, and runs only on an object whose flag is set; the field is empty for the others.
    /// ComponentToActor places the component on the object before the object's scale, in simulation axes.
    /// </summary>
    public class RaceTrackObjectComponent
    {
        private const string MeshField = "mesh";
        private const string ParticleSystemField = "particleSystem";
        private const string ActivatedByField = "activatedBy";
        private const int MatrixValueCount = 16;

        public readonly string ObjectName;
        public readonly bool IsParticleSystem;
        public readonly bool IsHidden;
        public readonly bool BlocksRigidBodies;
        public readonly string ActivatingField;
        public readonly Matrix4x4 ComponentToActor;

        public RaceTrackObjectComponent(JsonObject ComponentContent)
        {
            IsParticleSystem = ComponentContent.ContainsKey(ParticleSystemField);
            ActivatingField = string.Empty;
            if (IsParticleSystem)
            {
                ObjectName = ComponentContent[ParticleSystemField].GetValue<string>();
                if (ComponentContent.ContainsKey(ActivatedByField))
                {
                    ActivatingField = ComponentContent[ActivatedByField].GetValue<string>();
                }
            }
            else
            {
                ObjectName = ComponentContent[MeshField].GetValue<string>();
                IsHidden = ComponentContent["hidden"].GetValue<bool>();
                BlocksRigidBodies = ComponentContent["blocksRigidBodies"].GetValue<bool>();
            }

            JsonArray ArrayMatrixValue = ComponentContent["matrix"].AsArray();
            float[] ArrayValue = new float[MatrixValueCount];
            for (int V = 0; V < MatrixValueCount; ++V)
            {
                ArrayValue[V] = ArrayMatrixValue[V].GetValue<float>();
            }

            Matrix4x4 GltfComponentToActor = new Matrix4x4(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3], ArrayValue[4], ArrayValue[5], ArrayValue[6], ArrayValue[7],
                ArrayValue[8], ArrayValue[9], ArrayValue[10], ArrayValue[11], ArrayValue[12], ArrayValue[13], ArrayValue[14], ArrayValue[15]);
            Matrix4x4 GltfToSimulation = new Matrix4x4(1f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 1f);
            ComponentToActor = GltfToSimulation * GltfComponentToActor * GltfToSimulation;
        }
    }
}
