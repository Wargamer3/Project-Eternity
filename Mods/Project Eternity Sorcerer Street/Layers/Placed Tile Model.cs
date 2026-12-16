using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>One model of a square's terrain type, placed on that square.</summary>
    public class PlacedTileModel
    {
        public readonly Animated3DModel Model;
        public readonly Matrix World;
        public readonly float Opacity;
        public readonly int LayerIndex;

        public PlacedTileModel(Animated3DModel Model, Matrix World, float Opacity, int LayerIndex)
        {
            this.Model = Model;
            this.World = World;
            this.Opacity = Opacity;
            this.LayerIndex = LayerIndex;
        }
    }
}
