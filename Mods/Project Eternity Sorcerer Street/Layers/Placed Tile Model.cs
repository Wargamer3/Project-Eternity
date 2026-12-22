using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class PlacedTileModel
    {
        public readonly SceneryModel Model;
        public readonly Matrix World;
        public readonly float Opacity;
        public readonly int LayerIndex;

        public PlacedTileModel(SceneryModel Model, Matrix World, float Opacity, int LayerIndex)
        {
            this.Model = Model;
            this.World = World;
            this.Opacity = Opacity;
            this.LayerIndex = LayerIndex;
        }
    }
}
