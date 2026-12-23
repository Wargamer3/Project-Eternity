using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A FISH_MAP block of fishing.cfg: the fish of a map (-1 for the maps without a block), in all its waters or in a circle of them.
    /// </summary>
    public class DarkCloud2FishingPlace
    {
        /// <summary>
        /// A fish that may bite there (FISH_PLACE): its kind, how often next to the others, and how sooner (over 0) or later it bites.
        /// </summary>
        public class PlaceFish
        {
            public readonly int KindNumber;
            public float Rate;
            public float WaitBias;

            public PlaceFish(int KindNumber, float Rate, float WaitBias)
            {
                this.KindNumber = KindNumber;
                this.Rate = Rate;
                this.WaitBias = WaitBias;
            }
        }

        public readonly int MapNumber;

        /// <summary>
        /// The block's fish take the place of the ones the blocks before it gave.
        /// </summary>
        public readonly bool IsExclusive;
        public readonly List<PlaceFish> ListFish;
        private bool IsCircle;
        private Vector2 Center;
        private float Radius;

        public DarkCloud2FishingPlace(int MapNumber, bool IsExclusive)
        {
            this.MapNumber = MapNumber;
            this.IsExclusive = IsExclusive;
            ListFish = new List<PlaceFish>();
            IsCircle = false;
            Center = Vector2.Zero;
            Radius = 0f;
        }

        public void SetCircle(Vector2 Center, float Radius)
        {
            IsCircle = true;
            this.Center = Center;
            this.Radius = Radius;
        }

        /// <summary>
        /// CheckFishPlace.
        /// </summary>
        public bool Contains(Vector3 Position)
        {
            return !IsCircle || Vector2.Distance(Center, new Vector2(Position.X, Position.Z)) <= Radius;
        }
    }
}
