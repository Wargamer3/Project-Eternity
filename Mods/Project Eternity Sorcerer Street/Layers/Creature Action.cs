using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A board action played by a creature piece: its size follows the action's tables, then it returns to normal.
    /// A departed creature stays hidden until its next action replaces the departure.</summary>
    public sealed class CreatureAction
    {
        public enum Animations
        {
            // The fall from the sky played backward. The creature stretches upward and vanishes from its land until its next action.
            VanishFromLand,
            // The creature grows out of its land, overshoots its height, then settles at its normal size.
            RiseFromLand,
            // The creature falls from above, stretched thin, squashes on its land, then settles at its normal size.
            FallFromSky,
        }

        // Tables sampled at 60 frames per second. The last sample is the normal size.
        private const double RiseFromLandTime = 29d / 60d;
        private const double FallFromSkyTime = 39d / 60d;
        public const double DepartureTime = 39d / 60d;

        private static readonly List<float> ListRiseFromLandWidth = new List<float>()
        {
            0f, 0.02f, 0.04f, 0.06f, 0.08f, 0.1f, 0.12f, 0.14f, 0.16f, 0.18f,
            0.2f, 0.22f, 0.24f, 0.26f, 0.28f, 0.3f, 0.35f, 0.4f, 0.45f, 0.5f,
            0.55f, 0.6f, 0.65f, 0.7f, 0.75f, 0.8f, 0.85f, 0.9f, 0.95f, 1f
        };
        private static readonly List<float> ListRiseFromLandHeight = new List<float>()
        {
            0f, 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f, 0.8f, 0.9f,
            1f, 1.05f, 1.1f, 1.15f, 1.2f, 1.2f, 1.2f, 1.2f, 1.19f, 1.19f,
            1.18f, 1.16f, 1.14f, 1.12f, 1.1f, 1.08f, 1.06f, 1.04f, 1.02f, 1f
        };
        // The departure reads these tables backward. They are stored in falling order.
        private static readonly List<float> ListFallFromSkyWidth = new List<float>()
        {
            0.01f, 0.02f, 0.02f, 0.03f, 0.03f, 0.03f, 0.04f, 0.04f, 0.04f, 0.04f,
            0.05f, 0.05f, 0.05f, 0.05f, 0.05f, 0.15f, 0.29f, 0.42f, 0.54f, 0.65f,
            0.75f, 0.84f, 0.92f, 0.99f, 1.05f, 1.1f, 1.14f, 1.17f, 1.19f, 1.2f,
            1.18f, 1.16f, 1.14f, 1.12f, 1.1f, 1.08f, 1.06f, 1.04f, 1.02f, 1f
        };
        private static readonly List<float> ListFallFromSkyHeight = new List<float>()
        {
            9.5f, 8.92f, 8.36f, 7.82f, 7.3f, 6.8f, 6.32f, 5.86f, 5.42f, 5f,
            4.6f, 4.22f, 3.86f, 3.52f, 3.2f, 2.9f, 2.62f, 2.36f, 2.12f, 1.9f,
            1.7f, 1.52f, 1.36f, 1.22f, 1.1f, 1f, 0.92f, 0.86f, 0.82f, 0.8f,
            0.82f, 0.84f, 0.86f, 0.88f, 0.9f, 0.92f, 0.94f, 0.96f, 0.98f, 1f
        };

        private readonly double ActionTime;
        public readonly bool LeavesCreatureHidden;
        private readonly List<float> ListWidth;
        private readonly List<float> ListHeight;
        private double ElapsedSeconds;

        public bool IsFinished
        {
            get
            {
                return ElapsedSeconds >= ActionTime;
            }
        }

        public CreatureAction(Animations CreatureAnimation)
        {
            switch (CreatureAnimation)
            {
                case Animations.VanishFromLand:
                    ActionTime = DepartureTime;
                    LeavesCreatureHidden = true;
                    break;

                case Animations.RiseFromLand:
                    ActionTime = RiseFromLandTime;
                    ListWidth = ListRiseFromLandWidth;
                    ListHeight = ListRiseFromLandHeight;
                    break;

                case Animations.FallFromSky:
                    ActionTime = FallFromSkyTime;
                    ListWidth = ListFallFromSkyWidth;
                    ListHeight = ListFallFromSkyHeight;
                    break;
            }
        }

        public void Update(GameTime GameTime)
        {
            ElapsedSeconds = Math.Min(ActionTime, ElapsedSeconds + GameTime.ElapsedGameTime.TotalSeconds);
        }

        public Vector3 GetScale()
        {
            if (LeavesCreatureHidden)
            {
                return GetDepartureScale(ElapsedSeconds);
            }

            int LastSample = ListHeight.Count - 1;
            int Sample = Convert.ToInt32(Math.Floor(ElapsedSeconds / ActionTime * LastSample));
            return new Vector3(ListWidth[Sample], ListHeight[Sample], ListWidth[Sample]);
        }

        /// <summary>The fall from the sky read backward, then nothing once the creature has vanished.</summary>
        private static Vector3 GetDepartureScale(double ElapsedSeconds)
        {
            if (ElapsedSeconds >= DepartureTime)
            {
                return Vector3.Zero;
            }

            int LastSample = ListFallFromSkyHeight.Count - 1;
            int Sample = LastSample - Convert.ToInt32(Math.Floor(ElapsedSeconds / DepartureTime * LastSample));
            return new Vector3(ListFallFromSkyWidth[Sample], ListFallFromSkyHeight[Sample], ListFallFromSkyWidth[Sample]);
        }
    }
}
