using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A camera that stays in its place in a finished map (FIX_CAMERA) and looks at the character while it stands in one of its boxes. One without a
    /// box is for the whole map, wherever no other holds the character.
    /// </summary>
    public class GridFixedCamera
    {
        public Vector3 Position;

        /// <summary>
        /// FIX_CAMERA_OFF_GROUP: the parts that are in the way of the camera.
        /// </summary>
        public readonly List<string> ListHiddenGroup;
        private readonly List<BoundingBox> ListBox;
        private readonly List<Matrix> ListBoxInverse;

        public GridFixedCamera()
        {
            Position = Vector3.Zero;
            ListHiddenGroup = new List<string>();
            ListBox = new List<BoundingBox>();
            ListBoxInverse = new List<Matrix>();
        }

        /// <summary>
        /// Whether the camera has no box of its own.
        /// </summary>
        public bool IsForWholeMap
        {
            get
            {
                return ListBox.Count == 0;
            }
        }

        /// <summary>
        /// FIX_CAMERA_RECT: a box by its corners, its place, its turn and its size.
        /// </summary>
        public void AddBox(BoundingBox Box, Vector3 Place, Vector3 Rotation, Vector3 Scale)
        {
            Matrix World = Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                * Matrix.CreateTranslation(Place);
            ListBox.Add(Box);
            ListBoxInverse.Add(Matrix.Invert(World));
        }

        public bool Contains(Vector3 Point)
        {
            for (int B = 0; B < ListBox.Count; ++B)
            {
                if (ListBox[B].Contains(Vector3.Transform(Point, ListBoxInverse[B])) != ContainmentType.Disjoint)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
