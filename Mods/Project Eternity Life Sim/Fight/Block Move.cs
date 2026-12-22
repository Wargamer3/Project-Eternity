using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A block of a spell its user moves as it Sustains it: the section that is the block, and where the middle of its foot goes, in the frame of its barrier.
    public sealed class BlockMove
    {
        public readonly BarrierSection Block;
        public readonly Vector3 Destination;

        public BlockMove(BarrierSection Block, Vector3 Destination)
        {
            this.Block = Block;
            this.Destination = Destination;
        }
    }
}
