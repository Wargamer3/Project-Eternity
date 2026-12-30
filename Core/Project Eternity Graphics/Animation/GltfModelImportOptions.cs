using System;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>Explicit preparation of a privately loaded model before scene and GPU resources are created.</summary>
    public sealed class GltfModelImportOptions
    {
        /// <summary>Mirror the posed model along Z, including winding correction. Defaults to authored coordinates.</summary>
        public bool ReflectZ { get; set; }

        /// <summary>Provide the skinned lighting path for rigid meshes as well.</summary>
        public bool UseRigidLighting { get; set; }

        /// <summary>Retain decoded rigid vertices for a renderer that processes the mesh after loading.</summary>
        public bool KeepMeshVertices { get; set; }

        /// <summary>Switch authored rigid mesh LODs by projected screen size.</summary>
        public bool UseAuthoredLods { get; set; }

        /// <summary>Choose the decoded image's alpha convention explicitly.</summary>
        public GltfImage.ColorProcessings ColorProcessing { get; set; }

        /// <summary>The alpha the renderer cuts its textures at. Above 0, the smaller mip levels keep the first level's share of texels at
        /// or above it, so alpha-tested cutouts do not thin out at distance. 0 keeps the plain mean.</summary>
        public float AlphaCoverageReference { get; set; }

        /// <summary>Load each material's normal map into its parts, for a renderer that shades with them.</summary>
        public bool LoadNormalMaps { get; set; }

        /// <summary>Load the picture of each material that says how rough and how metallic its places are, for a renderer that shades with it.</summary>
        public bool LoadMaterialMaps { get; set; }

#if !WINDOWS_UAP
        public System.Collections.Generic.IReadOnlyList<string> DeferredMixamoClips { get; set; }
#endif

        public GltfImageCache SharedImages { get; set; }
        public GltfPreparedModel PreparedModel { get; set; }

        /// <summary>Optional custom skinned/rigid lighting effect; defaults to the shared game shader.</summary>
        public string SkinnedEffectAsset { get; set; }

        /// <summary>A lighting effect several models share, which the caller keeps and frees. Every part gives it all that is its own before it is drawn. Null for one
        /// of the model's own, made from SkinnedEffectAsset.</summary>
        public SkinnedBoneEffect BoneEffect { get; set; }

        /// <summary>Optional source adapter. It may change the loaded model but must not write the source file.</summary>
        public Action<ModelRoot> PrepareModel { get; set; }

    }
}
