using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The dust of the character's steps and falls (CRunEffect): eight puffs, each started in the last free place at the character's feet
    /// with 16 ticks of life, rising 0.3 and 0.03 less each tick. A puff is drawn 12 - 0.5 x life wide and 11 - 0.5 x life high (the game's 5.5 -
    /// 0.25 x life on its half-height fields), at an alpha of 10 x life over 128, unlit, from fx_foot and fx_foot2 in turn each tick.
    /// </summary>
    public class DungeonRunDust
    {
        public const int PuffCount = 8;
        public const int PuffLife = 16;
        public const float StartRise = 0.3f;
        public const float RiseLoss = 0.03f;
        private const float BaseWidth = 12f;
        private const float WidthLoss = 0.5f;
        private const float BaseHeight = 11f;
        private const float HeightLoss = 0.5f;
        private const float AlphaStep = 10f;
        private const float FullAlpha = 128f;

        /// <summary>
        /// The cell of fx_foot and fx_foot2 each puff shows.
        /// </summary>
        public static readonly Rectangle Source = new Rectangle(0, 0, 0x20, 0x20);

        public readonly Vector3[] ArrayPosition;
        public readonly float[] ArrayRise;
        public readonly int[] ArrayLife;

        /// <summary>
        /// The game's sw: which of the two sheets the puffs show this tick.
        /// </summary>
        public bool IsSecondSheet;

        public DungeonRunDust()
        {
            ArrayPosition = new Vector3[PuffCount];
            ArrayRise = new float[PuffCount];
            ArrayLife = new int[PuffCount];
            IsSecondSheet = false;
        }

        /// <summary>
        /// CRunEffect::Set: the last place without a puff takes it; with all eight up, none starts.
        /// </summary>
        public void Start(Vector3 Position)
        {
            int Place = -1;
            for (int P = 0; P < PuffCount; ++P)
            {
                if (ArrayLife[P] == 0)
                {
                    Place = P;
                }
            }

            if (Place < 0)
            {
                return;
            }

            ArrayPosition[Place] = Position;
            ArrayRise[Place] = StartRise;
            ArrayLife[Place] = PuffLife;
        }

        /// <summary>
        /// CRunEffect::Step, once a tick, and Draw's change of sheet.
        /// </summary>
        public void Update()
        {
            for (int P = 0; P < PuffCount; ++P)
            {
                if (ArrayLife[P] != 0)
                {
                    --ArrayLife[P];
                    ArrayRise[P] -= RiseLoss;
                    ArrayPosition[P].Y += ArrayRise[P];
                }
            }

            IsSecondSheet = !IsSecondSheet;
        }

        public void Reset()
        {
            for (int P = 0; P < PuffCount; ++P)
            {
                ArrayLife[P] = 0;
            }
        }

        public static float GetWidth(int Life)
        {
            return BaseWidth - WidthLoss * Life;
        }

        public static float GetHeight(int Life)
        {
            return BaseHeight - HeightLoss * Life;
        }

        public static float GetBrightness(int Life)
        {
            return AlphaStep * Life / FullAlpha;
        }
    }
}
