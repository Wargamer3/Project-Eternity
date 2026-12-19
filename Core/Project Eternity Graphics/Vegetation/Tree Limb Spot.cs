using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // Where a kitbash put a limb against its trunk, and how thick the limb is there, to keep the next limbs clear of it.
    public sealed class TreeLimbSpot
    {
        public readonly Vector3 Attach;
        public readonly float Radius;

        public TreeLimbSpot(Vector3 Attach, float Radius)
        {
            this.Attach = Attach;
            this.Radius = Radius;
        }
    }
}
