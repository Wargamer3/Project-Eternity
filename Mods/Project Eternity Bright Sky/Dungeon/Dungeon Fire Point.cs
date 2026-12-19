using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fire of a map part (CDungeonParts' fire_pos and fire_param). A PT_FIRE line makes a torch, with its flame and its glow; a PT_LIGHT line
    /// makes a glow alone. In a part set the position is in the part; on a floor it is in the world, with the centre of the cell that holds it.
    /// </summary>
    public class DungeonFirePoint
    {
        public const int FlameLayer = 1;
        public const int GlowLayer = 2;
        public const int TorchLayers = FlameLayer | GlowLayer;
        public const int LightLayers = GlowLayer;

        public readonly Vector3 Position;
        public readonly Vector3 CellCenter;
        public readonly int Layers;

        /// <summary>
        /// DrawFire's scale of the flame and the glow: 1 for a dungeon's fires, a town fire's first parameter.
        /// </summary>
        public readonly float Scale;

        public DungeonFirePoint(Vector3 Position, Vector3 CellCenter, int Layers)
            : this(Position, CellCenter, Layers, 1f)
        {
        }

        public DungeonFirePoint(Vector3 Position, Vector3 CellCenter, int Layers, float Scale)
        {
            this.Position = Position;
            this.CellCenter = CellCenter;
            this.Layers = Layers;
            this.Scale = Scale;
        }

        public bool HasLayer(int Layer)
        {
            return (Layers & Layer) == Layer;
        }
    }
}
