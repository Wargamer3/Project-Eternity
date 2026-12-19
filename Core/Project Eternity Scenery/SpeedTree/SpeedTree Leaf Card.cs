using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The card one texture choice and rocking group draw their leaves with at a level of detail (SpeedTreeRT's 36-byte SCard, 82883708):
    /// its size, the point of the texture it hangs from, the two angle offsets that rock it, the texture coordinates of its four corners,
    /// and the leaf mesh it draws instead when its texture asks for an existing one, the card's own copy.
    /// When the game fetches the leaves, the card also gets its four corners tilted by its rocking (82881868), in the frame that faces the camera:
    /// X toward the viewer, Y to the right and Z up.
    /// </summary>
    public sealed class SpeedTreeLeafCard
    {
        public const int CornerCount = 4;

        public readonly float Width;
        public readonly float Height;
        public readonly float PivotX;
        public readonly float PivotY;
        public readonly float FirstAngleOffset;
        public readonly float SecondAngleOffset;
        public readonly Vector2[] ArrayCornerTexcoord;
        public readonly Vector3[] ArrayCorner;
        public readonly bool HasMesh;
        public readonly SpeedTreeLeafCardMesh Mesh;

        public SpeedTreeLeafCard(float Width, float Height, float PivotX, float PivotY, float FirstAngleOffset, float SecondAngleOffset, Vector2[] ArrayCornerTexcoord, bool HasMesh, SpeedTreeLeafCardMesh Mesh)
        {
            this.Width = Width;
            this.Height = Height;
            this.PivotX = PivotX;
            this.PivotY = PivotY;
            this.FirstAngleOffset = FirstAngleOffset;
            this.SecondAngleOffset = SecondAngleOffset;
            this.ArrayCornerTexcoord = ArrayCornerTexcoord;
            ArrayCorner = new Vector3[CornerCount];
            this.HasMesh = HasMesh;
            this.Mesh = Mesh;
        }
    }
}
