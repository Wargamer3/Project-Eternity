using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_speedtrees extension of a glTF scene: the SpeedTree trees its nodes place, each with its "name", its SPT kept as it is in the buffer view
    /// "spt", its "randomSeed" (1 or 0 keep the SPT's own seed), its "sink", the height taken off the tree's Z, and in "wind" the settings of its wind,
    /// in degrees and seconds.
    /// </summary>
    public sealed class ScenerySpeedTreesExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_speedtrees";

        public ScenerySpeedTreesExtension(Scene ParentScene)
        {
        }
    }
}
