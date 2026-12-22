using System.Text.Json.Nodes;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Reads the draw flags the Dark Cloud export keeps on each material, under extras.rsm. They are the codes the game reads after the "__"
    /// of a frame's name (SetFrameAttr): renderMode 2 adds the part's colour to the screen (aPP), renderMode 4 subtracts it (aNN), selfIllumination 1
    /// draws it unlit (c), alphaReference drops texels below it (aXX) and depthWrite false keeps it out of the depth buffer (z).
    /// The engine reads only extras.rendering, so without this every additive effect drew as an ordinary blended part and darkened what was
    /// behind it. As soon as a material has data here the engine draws it in two passes (opaque texels with depth, the others blended without)
    /// instead of by its glTF alpha mode, so only the flags that need it are translated: a material whose flags are only an alpha reference or
    /// no depth write keeps the glTF mode the export gave it (MASK at the reference, BLEND without depth), which already draws it as the game does.
    /// </summary>
    public sealed class BrightSkyModelMetadata : IEffectGltfMetadata
    {
        private const string SourceFlagsName = "rsm";
        private const string RenderModeName = "renderMode";
        private const string SelfIlluminationName = "selfIllumination";
        private const string DepthWriteName = "depthWrite";

        /// <summary>
        /// The export's additive mode and the engine's: both add the colour times its alpha.
        /// </summary>
        private const int AdditiveRenderMode = 2;

        /// <summary>
        /// The export's subtractive mode. The engine has none: CharacterModel draws these parts on their own, between two inversions of the screen.
        /// </summary>
        private const int SubtractiveSourceMode = 4;

        /// <summary>
        /// The engine's render modes for a two-pass part: 0 culls its back faces, -1 draws both, as the glTF alpha modes do from doubleSided.
        /// </summary>
        private const int CulledRenderMode = 0;
        private const int DoubleSidedRenderMode = -1;

        public static readonly BrightSkyModelMetadata Instance = new BrightSkyModelMetadata();

        private BrightSkyModelMetadata()
        {
        }

        public JsonObject Effect(ModelRoot Model)
        {
            return NeutralEffectMetadata.Instance.Effect(Model);
        }

        public JsonObject Material(Material Material)
        {
            JsonObject SourceFlags = GetTranslatedFlags(Material);
            if (SourceFlags == null)
            {
                return NeutralEffectMetadata.Instance.Material(Material);
            }

            JsonObject MaterialData = new JsonObject();
            JsonValue SelfIllumination = SourceFlags[SelfIlluminationName] as JsonValue;
            float SelfIlluminationValue;
            if (SelfIllumination != null && SelfIllumination.TryGetValue(out SelfIlluminationValue))
            {
                MaterialData[SelfIlluminationName] = SelfIlluminationValue;
            }

            return MaterialData;
        }

        public JsonNode Billboard(Node Node)
        {
            return NeutralEffectMetadata.Instance.Billboard(Node);
        }

        public JsonNode Opacity(Material Material)
        {
            return NeutralEffectMetadata.Instance.Opacity(Material);
        }

        public int RenderMode(Material Material)
        {
            JsonObject SourceFlags = GetTranslatedFlags(Material);
            if (SourceFlags == null)
            {
                return NeutralEffectMetadata.Instance.RenderMode(Material);
            }

            if (GetSourceMode(SourceFlags) == AdditiveRenderMode)
            {
                return AdditiveRenderMode;
            }

            if (Material.DoubleSided)
            {
                return DoubleSidedRenderMode;
            }

            return CulledRenderMode;
        }

        public JsonObject Playlist(Material Material)
        {
            return NeutralEffectMetadata.Instance.Playlist(Material);
        }

        /// <summary>
        /// The materials blended by their picture's alpha add their colour from now on.
        /// </summary>
        public static void AddBlendedMaterials(ModelRoot Model)
        {
            foreach (Material ActiveMaterial in Model.LogicalMaterials)
            {
                JsonObject SourceFlags = GetSourceFlags(ActiveMaterial);
                if (ActiveMaterial.Alpha == AlphaMode.BLEND && SourceFlags != null && GetSourceMode(SourceFlags) != SubtractiveSourceMode)
                {
                    SourceFlags[RenderModeName] = AdditiveRenderMode;
                }
            }
        }

        /// <summary>
        /// Whether the game subtracts the material's colour from the screen (aNN).
        /// </summary>
        public static bool IsSubtractive(Material Material)
        {
            JsonObject SourceFlags = GetSourceFlags(Material);
            if (SourceFlags == null)
            {
                return false;
            }

            return GetSourceMode(SourceFlags) == SubtractiveSourceMode;
        }

        /// <summary>
        /// Whether the material blends by its picture's alpha and still writes its depth, as the game does without the frame's z code: a hood
        /// whose picture also holds cut-out leaves hides what is drawn behind it later. The engine's blended parts write none by themselves.
        /// </summary>
        public static bool IsBlendedWithDepth(Material Material)
        {
            if (Material.Alpha != AlphaMode.BLEND)
            {
                return false;
            }

            JsonObject SourceFlags = GetSourceFlags(Material);
            if (SourceFlags == null)
            {
                return true;
            }

            if (GetTranslatedFlags(Material) != null)
            {
                return false;
            }

            JsonValue DepthWrite = SourceFlags[DepthWriteName] as JsonValue;
            bool WritesDepth;
            if (DepthWrite != null && DepthWrite.TryGetValue(out WritesDepth))
            {
                return WritesDepth;
            }

            return true;
        }

        /// <summary>
        /// Whether the engine draws the material from its flags (additive, subtractive, or out of the lights) and not by its glTF mode.
        /// </summary>
        public static bool IsDrawnFromFlags(Material Material)
        {
            return GetTranslatedFlags(Material) != null;
        }

        /// <summary>
        /// The material's flags when one of them needs the engine's material data: an additive or subtractive mode, or unlit. Otherwise null.
        /// </summary>
        private static JsonObject GetTranslatedFlags(Material Material)
        {
            JsonObject SourceFlags = GetSourceFlags(Material);
            if (SourceFlags == null)
            {
                return null;
            }

            int SourceMode = GetSourceMode(SourceFlags);
            if (SourceMode == AdditiveRenderMode || SourceMode == SubtractiveSourceMode || SourceFlags[SelfIlluminationName] != null)
            {
                return SourceFlags;
            }

            return null;
        }

        private static int GetSourceMode(JsonObject SourceFlags)
        {
            JsonValue SourceMode = SourceFlags[RenderModeName] as JsonValue;
            int SourceModeValue;
            if (SourceMode != null && SourceMode.TryGetValue(out SourceModeValue))
            {
                return SourceModeValue;
            }

            return 0;
        }

        private static JsonObject GetSourceFlags(Material Material)
        {
            if (Material == null)
            {
                return null;
            }

            JsonObject Extras = Material.Extras as JsonObject;
            if (Extras == null)
            {
                return null;
            }

            return Extras[SourceFlagsName] as JsonObject;
        }
    }
}
