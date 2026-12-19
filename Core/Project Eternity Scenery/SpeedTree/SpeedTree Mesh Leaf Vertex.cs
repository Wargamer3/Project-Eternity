using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A vertex of a leaf drawn with a leaf mesh (825F0A28): the leaf's center as position, the mesh vertex's tangent basis turned into the leaf's frame,
    /// the mesh's texture coordinates, then the mesh vertex's offset from the center, the leaf's angle index, and the X and Z components of the leaf's
    /// tangent, binormal and normal, from which the game's shader places the offset.
    /// </summary>
    public sealed class SpeedTreeMeshLeafVertex : SpeedTreeVertex
    {
        public Vector3 MeshOffset;
        public float LeafAngleIndex;
        public Vector3 FrameX;
        public Vector3 FrameZ;
    }
}
