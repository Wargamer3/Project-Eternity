using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // A spray of leaf cards on one limb, with the twigs that carry them, which the card level draws as one or two textured quads.
    public sealed class TreeCardSpray
    {
        public readonly List<TreeBakePiece> ListPieces;
        // The limb the spray hangs from, -1 for the cards around the trunk, with the limb's attach and wind phase.
        public readonly int Limb;
        public readonly Vector3 LimbAttach;
        public readonly float LimbPhase;
        public readonly TreeCardFrame Frame;
        // How far its farthest card point lies from the frame's middle.
        public readonly float Reach;

        public TreeCardSpray(List<TreeBakePiece> ListCards)
        {
            ListPieces = new List<TreeBakePiece>(ListCards);
            Limb = ListCards[0].Limb;
            LimbAttach = ListCards[0].LimbAttach;
            LimbPhase = ListCards[0].LimbPhase;
            List<Vector3> ListPoints = new List<Vector3>();
            foreach (TreeBakePiece Card in ListCards)
            {
                ListPoints.AddRange(Card.ArrayPositions);
            }
            Frame = new TreeCardFrame(ListPoints);
            Reach = 0f;
            foreach (Vector3 Point in ListPoints)
            {
                Reach = System.Math.Max(Reach, Vector3.Distance(Point, Frame.Middle));
            }
        }
    }
}
