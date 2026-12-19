using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where each piece model or box of a frame drew and at which detail level, for the editor's active LOD overlay. Nothing is kept
    // while disabled. The points are absolute render coordinates; the last finished frame is the shown one.
    public sealed class DrawnPieceLods
    {
        // Levels below 0: the model's detail levels all left it out, or the piece fell back to a box.
        public const int HiddenLevel = -1;
        public const int BoxLevel = -2;

        public bool Enabled;
        readonly List<Vector3> ListPoints;
        readonly List<int> ListLevels;
        public readonly List<Vector3> ListShownPoints;
        public readonly List<int> ListShownLevels;

        public DrawnPieceLods()
        {
            ListPoints = new List<Vector3>();
            ListLevels = new List<int>();
            ListShownPoints = new List<Vector3>();
            ListShownLevels = new List<int>();
        }

        // RenderPoint is relative to the world anchor of the draw in progress.
        public void Add(Vector3 RenderPoint, int Level)
        {
            if (!Enabled)
            {
                return;
            }
            ListPoints.Add(WorldAnchor.Absolute(RenderPoint));
            ListLevels.Add(Level);
        }

        public void EndFrame()
        {
            ListShownPoints.Clear();
            ListShownLevels.Clear();
            ListShownPoints.AddRange(ListPoints);
            ListShownLevels.AddRange(ListLevels);
            ListPoints.Clear();
            ListLevels.Clear();
        }
    }
}
