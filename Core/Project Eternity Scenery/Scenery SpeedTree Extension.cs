using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The PE_speedtree extension of a glTF node: the node places "tree", an index in its scene's PE_speedtrees, by its transform, which takes the tree's
    /// Z-up space to the scene. The tree draws the parts its "useBranches", "useFronds", "useLeaves" and "useBillboards" keep, each with its
    /// "branchMaterial", "frondMaterial", "leafMaterial" or "billboardMaterial", a part without one drawing nothing; its level of detail comes from
    /// "lodNearDistance", "lodFarDistance" and "lodLevelOverride", and its wind matrices are shifted by "windMatrixOffset". "lightMaps" holds,
    /// as "branches", "leafCards", "billboards" and "meshLeaves", each part's vertex light map: its "scales" and its "samples" as PE_light_map stores
    /// them, vertex V taking sample V; a vertex past the last sample has none.
    /// </summary>
    public sealed class ScenerySpeedTreeExtension : SceneryJsonExtension
    {
        public const string ExtensionName = "PE_speedtree";

        public ScenerySpeedTreeExtension(Node ParentNode)
        {
        }
    }
}
