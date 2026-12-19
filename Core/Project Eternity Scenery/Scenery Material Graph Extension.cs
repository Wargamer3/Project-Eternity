using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_material_graph extension of a glTF material: its steps, each an operation, three input registers and a value;
    /// the glTF textures its samples read by slot, -1 for white; the six faces of its cube map, +X, -X, +Y, -Y, +Z and -Z, when it samples one;
    /// the registers of its outputs; its blend mode; whether it is unlit; and its opacity mask clip value.
    /// </summary>
    public sealed class SceneryMaterialGraphExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_material_graph";

        public SceneryMaterialGraphExtension(Material ParentMaterial)
        {
        }
    }
}
