using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    // Character-owned morphs driven by final joint angles, independent of clips.
    // Metadata is a JSON string in mesh.extras.poseCorrectives. Samples contain
    // absolute bend degrees and glTF target indices; -1 is the uncorrected pose.
    internal sealed class JointPoseCorrectives
    {
        public sealed class Sample
        {
            public float Angle { get; set; }
            public int Target { get; set; }
        }

        public sealed class Joint
        {
            public List<int> ListNodes;
            [JsonPropertyName("Bones")]
            public List<string> ListBones { get; set; }
            [JsonPropertyName("Samples")]
            public List<Sample> ListSamples { get; set; }

            public Joint()
            {
                ListNodes = new List<int>();
            }
        }

        readonly List<Joint> ListJoints;
        public readonly float[] ArrayWeights;
        readonly float[] ArrayPreviousWeights;

        public JointPoseCorrectives(Mesh Mesh, ArmatureInstance Armature, int TargetCount)
        {
            ListJoints = JsonSerializer.Deserialize<List<Joint>>(Mesh.Extras["poseCorrectives"].GetValue<string>());
            ArrayWeights = new float[TargetCount];
            ArrayPreviousWeights = new float[TargetCount];
            foreach (Joint Joint in ListJoints)
            {
                foreach (string Bone in Joint.ListBones)
                {
                    for (int L = 0; L < Armature.LogicalNodes.Count; L++)
                    {
                        if (Armature.LogicalNodes[L].Name == Bone)
                        {
                            Joint.ListNodes.Add(L);
                            break;
                        }
                    }
                }
            }
        }

        public bool Update(ArmatureInstance Armature)
        {
            Array.Clear(ArrayWeights, 0, ArrayWeights.Length);
            foreach (Joint Joint in ListJoints)
            {
                Vector3 Start = Armature.LogicalNodes[Joint.ListNodes[0]].ModelMatrix.Translation;
                Vector3 Middle = Armature.LogicalNodes[Joint.ListNodes[1]].ModelMatrix.Translation;
                Vector3 End = Armature.LogicalNodes[Joint.ListNodes[2]].ModelMatrix.Translation;
                float Dot = Vector3.Dot(Vector3.Normalize(Middle - Start), Vector3.Normalize(End - Middle));
                float Angle = MathF.Acos(Math.Clamp(Dot, -1f, 1f)) * 180f / MathF.PI;
                Sample Low = Joint.ListSamples[0];
                Sample High = Joint.ListSamples[Joint.ListSamples.Count - 1];
                for (int S = 1; S < Joint.ListSamples.Count; S++)
                {
                    Low = Joint.ListSamples[S - 1];
                    High = Joint.ListSamples[S];
                    if (Angle <= High.Angle)
                    {
                        break;
                    }
                }
                float Weight = Math.Clamp((Angle - Low.Angle) / (High.Angle - Low.Angle), 0f, 1f);
                if (Low.Target >= 0)
                {
                    ArrayWeights[Low.Target] += 1f - Weight;
                }
                if (High.Target >= 0)
                {
                    ArrayWeights[High.Target] += Weight;
                }
            }
            bool Changed = false;
            for (int W = 0; W < ArrayWeights.Length; W++)
            {
                if (Math.Abs(ArrayWeights[W] - ArrayPreviousWeights[W]) > .00001f)
                {
                    Changed = true;
                }
                ArrayPreviousWeights[W] = ArrayWeights[W];
            }
            return Changed;
        }
    }
}
