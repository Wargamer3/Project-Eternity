using System;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>Explicit preparation of a privately loaded model before scene and GPU resources are created.</summary>
    public sealed class GltfModelImportOptions
    {
        /// <summary>Mirror the posed model along Z, including winding correction. Defaults to authored coordinates.</summary>
        public bool ReflectZ { get; init; }

        /// <summary>Provide the skinned lighting path for rigid meshes as well.</summary>
        public bool UseRigidLighting { get; init; }

        /// <summary>Retain decoded rigid vertices for a renderer that processes the mesh after loading.</summary>
        public bool KeepMeshVertices { get; init; }

        /// <summary>Choose the decoded image's alpha convention explicitly.</summary>
        public GltfImage.ColorProcessings ColorProcessing { get; init; }

        /// <summary>Optional custom skinned/rigid lighting effect; defaults to the shared game shader.</summary>
        public string SkinnedEffectAsset { get; set; }

        /// <summary>Optional source adapter. It may change the loaded model but must not write the source file.</summary>
        public Action<ModelRoot> PrepareModel { get; init; }
    }
}
