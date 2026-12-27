using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A number a hit raises over where it landed (CHitValue): the damage a monster or Toan took, or the money Toan picked up. Its digits,
    /// 12 by 18 texels of stayframe, sit right to left from the units, which always show, to the highest digit that is not 0. Each digit hops
    /// from 48 pixels over the point, first down then up, the units in 40 ticks and each higher place more slowly. The number fades in by 3 a
    /// tick; once the units land it fades out, 1.2 times as fast, and is gone. A hit that hurt nothing shows a mark of itempack instead, whose
    /// fading turns over every tick once it lands, flickering faster and faster until it is gone.
    /// </summary>
    public class DungeonHitValue
    {
        public enum HitValueKinds { Monster, Gold, Player, Zero }

        public const int PlaceCount = 5;
        public const int NoDigit = -1;
        public const int DigitWidth = 12;
        public const int DigitHeight = 18;
        public const int MarkU = 0;
        public const int MarkV = 128;
        public const int MarkWidth = 72;
        public const int MarkHeight = 24;
        public const float Lift = 48f;
        public const float MaximumAlpha = 128f;
        public const int MaximumAmount = 99999;

        private const int MonsterDigitV = 0x9E;
        private const int GoldDigitV = 0x8C;
        private const int PlayerDigitV = 0x7C;
        private const float BounceHeight = 48f;
        private const float StartAlphaSpeed = 3f;
        private const float FadeTurn = -1.2f;
        private const float UnitsHopTicks = 20f;
        private const float HopTicksPerPlace = 5f;
        private const int UnitsPlace = 0;
        private const int NoLastPlace = -1;

        public readonly int[] ArrayDigit;
        public readonly float[] ArrayDigitAngle;

        public HitValueKinds Kind;

        /// <summary>
        /// The point the number hops over: in the world, or from Toan's feet when it follows him.
        /// </summary>
        public Vector3 Position;
        public bool FollowsPlayer;

        /// <summary>
        /// The character the number stays on.
        /// </summary>
        public DungeonPlayer FollowedPlayer;
        public bool IsActive;

        /// <summary>
        /// The PS2's alpha, 128 for opaque.
        /// </summary>
        public float Alpha;

        private float AlphaSpeed;
        private int LastPlace;

        /// <summary>
        /// The row of stayframe the digits come from: red for monsters, yellow for money, blue for Toan.
        /// </summary>
        public int DigitV
        {
            get
            {
                switch (Kind)
                {
                    case HitValueKinds.Gold:
                        return GoldDigitV;

                    case HitValueKinds.Player:
                        return PlayerDigitV;

                    default:
                        return MonsterDigitV;
                }
            }
        }

        public DungeonHitValue()
        {
            ArrayDigit = new int[PlaceCount];
            ArrayDigitAngle = new float[PlaceCount];
            Kind = HitValueKinds.Monster;
            Position = Vector3.Zero;
            FollowsPlayer = false;
            FollowedPlayer = null;
            IsActive = false;
            Alpha = 0f;
            AlphaSpeed = 0f;
            LastPlace = NoLastPlace;
        }

        /// <summary>
        /// EntryValue. The amount is kept between 0 and 99999, the five places the game has.
        /// </summary>
        public void Set(Vector3 Position, int Amount, HitValueKinds Kind, bool FollowsPlayer)
        {
            this.Position = Position;
            this.Kind = Kind;
            this.FollowsPlayer = FollowsPlayer;
            FollowedPlayer = null;
            IsActive = true;
            Alpha = 0f;
            AlphaSpeed = StartAlphaSpeed;
            LastPlace = UnitsPlace;

            for (int P = 0; P < PlaceCount; ++P)
            {
                ArrayDigit[P] = NoDigit;
                ArrayDigitAngle[P] = -MathHelper.Pi;
            }

            if (Kind == HitValueKinds.Zero)
            {
                return;
            }

            int RemainingAmount = Math.Min(MaximumAmount, Math.Max(0, Amount));
            int Divisor = 10000;
            bool HasSeenDigit = false;
            for (int P = PlaceCount - 1; P >= 0; --P)
            {
                int Digit = RemainingAmount / Divisor;
                if (Digit > 0)
                {
                    HasSeenDigit = true;
                }

                if (P == UnitsPlace || HasSeenDigit)
                {
                    ArrayDigit[P] = Digit;
                    RemainingAmount -= Digit * Divisor;
                }

                Divisor /= 10;
            }
        }

        /// <summary>
        /// CHitValue::Step.
        /// </summary>
        public void Update()
        {
            if (!IsActive)
            {
                return;
            }

            if (Kind == HitValueKinds.Zero)
            {
                ArrayDigitAngle[UnitsPlace] += MathHelper.Pi / UnitsHopTicks;
                if (ArrayDigitAngle[UnitsPlace] >= MathHelper.Pi)
                {
                    ArrayDigitAngle[UnitsPlace] = MathHelper.Pi;
                    AlphaSpeed *= FadeTurn;
                }
            }
            else
            {
                for (int P = 0; P < PlaceCount; ++P)
                {
                    if (ArrayDigit[P] == NoDigit)
                    {
                        continue;
                    }

                    ArrayDigitAngle[P] += MathHelper.Pi / (UnitsHopTicks + HopTicksPerPlace * P);
                    if (ArrayDigitAngle[P] >= MathHelper.Pi)
                    {
                        ArrayDigitAngle[P] = MathHelper.Pi;
                        if (P == LastPlace)
                        {
                            AlphaSpeed *= FadeTurn;
                            LastPlace = NoLastPlace;
                        }
                    }
                }
            }

            Alpha += AlphaSpeed;
            if (AlphaSpeed > 0f && Alpha >= MaximumAlpha)
            {
                Alpha = MaximumAlpha;
            }

            if (AlphaSpeed < 0f && Alpha <= 0f)
            {
                Alpha = 0f;
                IsActive = false;
            }
        }

        /// <summary>
        /// How far over its resting height a place stands this tick, in pixels of the 640 by 480 screen: below it first, then above.
        /// </summary>
        public int GetBounce(int Place)
        {
            return (int)(BounceHeight * Math.Sin(ArrayDigitAngle[Place]));
        }
    }
}
