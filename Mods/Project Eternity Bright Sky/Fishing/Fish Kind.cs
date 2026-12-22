using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A kind of fish (fish_info): its model's length, its sizes (ten times as much in centimetres), the fishing points those are worth, and how
    /// much it likes each of the thirteen baits.
    /// </summary>
    public class FishKind
    {
        public const int KindCount = 18;
        public const int NoKind = -1;

        /// <summary>
        /// The Mardan Garayan (5) and the Baron Garayan (17), counted apart (mardan_garayan_caught).
        /// </summary>
        public const int MardanGarayan = 5;
        public const int BaronGarayan = 17;

        /// <summary>
        /// Under the least size a fish still reaches half of it, worth half the least points.
        /// </summary>
        private const float SmallestShare = 0.5f;
        private const float GrowthShare = 4f;
        private const float StuntShare = 8f;

        /// <summary>
        /// FishMsg: the message of its name in the menus' files, after the first.
        /// </summary>
        private const int FirstNameMessage = 30;
        private static readonly int[] ArrayNameMessage = { 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 0, 1, 2, 3, 4, 5, 6, 7 };

        public static readonly FishKind[] ArrayKind =
        {
            new FishKind(17f, 10f, 20f, 20f, 50f, new float[] { 1f, 0f, 0f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0f, 0f, 0f, 0f }),
            new FishKind(19.5f, 8f, 16f, 10f, 30f, new float[] { 0f, 0.5f, 0.5f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0f, 0.5f, 0.5f, 1f }),
            new FishKind(25.5f, 8f, 19f, 8f, 25f, new float[] { 0f, 0.5f, 0.5f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 1f, 0.5f, 0.5f, 0f }),
            new FishKind(35.4f, 12f, 24f, 30f, 60f, new float[] { 0.5f, 0f, 0f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0f, 0f, 0f, 1f }),
            new FishKind(28f, 8f, 16f, 10f, 40f, new float[] { 0f, 0.5f, 0.5f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0f, 0.5f, 0.5f, 1f }),
            new FishKind(21f, 10f, 16f, 200f, 400f, new float[] { 0f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 0f }),
            new FishKind(20f, 6f, 12f, 15f, 40f, new float[] { 0f, 1f, 0.5f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0.5f, 0.5f, 0.5f, 0f }),
            new FishKind(20f, 6f, 10f, 20f, 50f, new float[] { 0f, 0.5f, 1f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0.5f, 0.5f, 0.5f, 0f }),
            new FishKind(1f, 1f, 2f, 1f, 2f, new float[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f }),
            new FishKind(21f, 8f, 16f, 100f, 200f, new float[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f }),
            new FishKind(20f, 8f, 16f, 40f, 80f, new float[] { 0f, 0.5f, 0.5f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0.5f, 1f, 0.5f, 0.5f }),
            new FishKind(20f, 6f, 12f, 20f, 40f, new float[] { 1f, 0.5f, 0.5f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0f, 0.5f, 0.5f, 0f }),
            new FishKind(15f, 6f, 12f, 10f, 30f, new float[] { 1f, 0.5f, 0.5f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0f, 0.5f, 0.5f, 0f }),
            new FishKind(21f, 10f, 20f, 35f, 70f, new float[] { 0f, 0f, 0f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0f, 0f, 0f, 1f }),
            new FishKind(21f, 8f, 16f, 15f, 40f, new float[] { 0f, 0f, 0f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 1f, 0.5f, 0.5f, 0f }),
            new FishKind(20f, 8f, 20f, 20f, 40f, new float[] { 0f, 0f, 0f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0.5f, 1f, 0.5f, 0f }),
            new FishKind(20f, 8f, 14f, 20f, 40f, new float[] { 0f, 0f, 0f, 0.2f, 0.2f, 0.2f, 0f, 0.2f, 0f, 0.5f, 0.5f, 1f, 1f }),
            new FishKind(21f, 10f, 30f, 600f, 1000f, new float[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.5f, 0f, 0f, 0f })
        };

        public readonly float ModelSize;
        public readonly float MinimumSize;
        public readonly float MaximumSize;
        public readonly float MinimumPoints;
        public readonly float MaximumPoints;
        public readonly float[] ArrayBaitTaste;

        public FishKind(float ModelSize, float MinimumSize, float MaximumSize, float MinimumPoints, float MaximumPoints, float[] ArrayBaitTaste)
        {
            this.ModelSize = ModelSize;
            this.MinimumSize = MinimumSize;
            this.MaximumSize = MaximumSize;
            this.MinimumPoints = MinimumPoints;
            this.MaximumPoints = MaximumPoints;
            this.ArrayBaitTaste = ArrayBaitTaste;
        }

        public static bool IsGarayan(int Kind)
        {
            return Kind == MardanGarayan || Kind == BaronGarayan;
        }

        /// <summary>
        /// GetFishMsgNo.
        /// </summary>
        public static int GetNameMessage(int Kind)
        {
            if (Kind < 0 || Kind >= KindCount)
            {
                return 0;
            }

            return FirstNameMessage + ArrayNameMessage[Kind];
        }

        /// <summary>
        /// CFish::SetScale: the size for a bell-shaped deviation around 0 (nrnd), a quarter of the range a unit above the least size, an eighth
        /// under it.
        /// </summary>
        public float GetSize(float Deviation)
        {
            float Range = MaximumSize - MinimumSize;
            float Size = MinimumSize;
            if (Deviation >= 0f)
            {
                Size += Deviation * Range / GrowthShare;
            }
            else
            {
                Size += Deviation * Range / StuntShare;
            }

            return Math.Min(Math.Max(Size, SmallestShare * MinimumSize), MaximumSize);
        }

        /// <summary>
        /// CFish::GetFP.
        /// </summary>
        public int GetPoints(float Size)
        {
            if (Size >= MinimumSize)
            {
                return (int)(MinimumPoints + (MaximumPoints - MinimumPoints) * (Size - MinimumSize) / (MaximumSize - MinimumSize));
            }

            return (int)(MinimumPoints - SmallestShare * (MinimumPoints * (MinimumSize - Size) / (MinimumSize - SmallestShare * MinimumSize)));
        }
    }
}
