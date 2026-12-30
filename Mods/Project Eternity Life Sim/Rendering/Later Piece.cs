using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A piece whose parts with holes or glass wait for every solid surface to be drawn.
    /// </summary>
    public sealed class LaterPiece
    {
        public readonly LifeSimModel Model;
        public readonly Matrix World;
        public readonly ModelLight Light;
        public readonly Vector3 Tint;
        public readonly int AuthoredLod;
        // Its glass is drawn from the farthest to the nearest, with the other glazed pieces.
        public readonly bool IsGlazed;
        public readonly Structure Owner;
        public readonly PlacedPiece Piece;
        public readonly Vector3 Shift;

        public LaterPiece(LifeSimModel Model, Matrix World, ModelLight Light, Vector3 Tint, int AuthoredLod, bool IsGlazed, Structure Owner, PlacedPiece Piece, Vector3 Shift)
        {
            this.Model = Model;
            this.World = World;
            this.Light = Light;
            this.Tint = Tint;
            this.AuthoredLod = AuthoredLod;
            this.IsGlazed = IsGlazed;
            this.Owner = Owner;
            this.Piece = Piece;
            this.Shift = Shift;
        }
    }
}
