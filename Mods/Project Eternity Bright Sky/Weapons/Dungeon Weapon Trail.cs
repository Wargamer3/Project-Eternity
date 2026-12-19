using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The ribbon a swung weapon leaves behind it (CWeaponEffect, the game's CWeaponFx). It remembers where the weapon's two frames dcol0 and
    /// dcol1 stood on each of the last 32 steps, in a ring. A hit starts it over (Start, CWeaponEffect::Set) with its hold, fade and fade-out;
    /// every tick afterwards (Step, run after the character's code as motionDrive runs at the end of MoveChara) lays one more step and fades all
    /// of them. A piece of the ribbon is drawn between two used steps that follow each other in the ring; Start writes its step and moves on,
    /// then Step moves on again before it writes, so the slot between the two stays out of the ribbon, as in the game.
    /// </summary>
    public class DungeonWeaponTrail
    {
        public const int StepCount = 32;
        public const string RootFrame = "dcol0";
        public const string TipFrame = "dcol1";
        public const int NoElement = -1;

        private const float FullStrength = 255f;
        private const float StartAlpha = 128f;
        private const int PlainRootShade = 0x40;
        private const int PlainTipShade = 6;
        private const int ElementShadeShift = 2;
        private const float TipShadeDivisor = 10f;

        // wep_rgb: Fire, Ice, Thunder, Wind and Holy.
        private static readonly Color[] ArrayElementColor;

        private readonly Vector3[] ArrayRoot;
        private readonly Vector3[] ArrayTip;
        private readonly float[] ArrayAlpha;
        private readonly bool[] ArrayIsUsed;
        private int Cursor;
        private int Timer;
        private int HoldTicks;
        private float Strength;
        private float Fade;
        private float FadeOut;
        private Color _RootColor;
        private Color _TipColor;

        static DungeonWeaponTrail()
        {
            ArrayElementColor = new Color[]
            {
                new Color(0xFF, 0x3C, 0x00), new Color(0x64, 0xC8, 0xFF), new Color(0xFF, 0xFF, 0x64), new Color(0x8A, 0xFF, 0xBC),
                new Color(0xE3, 0x96, 0xAD),
            };
        }

        public DungeonWeaponTrail()
        {
            ArrayRoot = new Vector3[StepCount];
            ArrayTip = new Vector3[StepCount];
            ArrayAlpha = new float[StepCount];
            ArrayIsUsed = new bool[StepCount];
            Strength = 0f;
            HoldTicks = 0;
            Fade = 0f;
            FadeOut = 0f;
            Reset();
            SetElement(NoElement);
        }

        /// <summary>
        /// A new floor or character: no step is drawn any more and the ring starts from its first slot.
        /// </summary>
        public void Reset()
        {
            for (int S = 0; S < StepCount; ++S)
            {
                ArrayIsUsed[S] = false;
            }

            Cursor = 0;
            Timer = 0;
        }

        /// <summary>
        /// SetWeaponColor: grey 0x40 at dcol0 and 6 at dcol1 for a weapon without element, else the element's colour divided by 4 at dcol0 and
        /// by 40 at dcol1.
        /// </summary>
        public void SetElement(int Element)
        {
            if (Element < 0 || Element >= ArrayElementColor.Length)
            {
                _RootColor = new Color(PlainRootShade, PlainRootShade, PlainRootShade);
                _TipColor = new Color(PlainTipShade, PlainTipShade, PlainTipShade);
                return;
            }

            Color ElementColor = ArrayElementColor[Element];
            int Red = ElementColor.R >> ElementShadeShift;
            int Green = ElementColor.G >> ElementShadeShift;
            int Blue = ElementColor.B >> ElementShadeShift;
            _RootColor = new Color(Red, Green, Blue);
            _TipColor = new Color((int)(Red / TipShadeDivisor), (int)(Green / TipShadeDivisor), (int)(Blue / TipShadeDivisor));
        }

        /// <summary>
        /// CWeaponEffect::Set: the trail is laid at full strength for HoldTicks ticks, then loses FadeOut a tick; its first step, at 128, is
        /// where the weapon stands now.
        /// </summary>
        public void Start(int HoldTicks, float Fade, float FadeOut, Vector3 Root, Vector3 Tip)
        {
            this.HoldTicks = HoldTicks;
            this.Fade = Fade;
            this.FadeOut = FadeOut;
            Strength = FullStrength;
            Timer = 0;

            ArrayRoot[Cursor] = Root;
            ArrayTip[Cursor] = Tip;
            ArrayAlpha[Cursor] = StartAlpha;
            ArrayIsUsed[Cursor] = true;

            ++Cursor;
            if (Cursor >= StepCount)
            {
                Cursor = 0;
            }
        }

        /// <summary>
        /// Whether the next Step lays a step, and so needs where the weapon stands.
        /// </summary>
        public bool LaysNextStep()
        {
            if (Timer < HoldTicks)
            {
                return Strength > 0f;
            }

            return Strength - FadeOut > 0f;
        }

        /// <summary>
        /// CWeaponEffect::Step: once held, the strength drops by FadeOut; while some is left a step is laid at it where the weapon stands. Then
        /// every used step loses Fade, and one that reaches 0 is no longer drawn.
        /// </summary>
        public void Step(Vector3 Root, Vector3 Tip)
        {
            if (Timer < HoldTicks)
            {
                ++Timer;
            }
            else
            {
                Strength -= FadeOut;
                if (Strength <= 0f)
                {
                    Strength = 0f;
                }
            }

            if (Strength > 0f)
            {
                ++Cursor;
                if (Cursor >= StepCount)
                {
                    Cursor = 0;
                }

                ArrayRoot[Cursor] = Root;
                ArrayTip[Cursor] = Tip;
                ArrayAlpha[Cursor] = Strength;
                ArrayIsUsed[Cursor] = true;
            }

            for (int S = 0; S < StepCount; ++S)
            {
                if (ArrayIsUsed[S])
                {
                    ArrayAlpha[S] -= Fade;
                    if (ArrayAlpha[S] <= 0f)
                    {
                        ArrayIsUsed[S] = false;
                    }
                }
            }
        }

        /// <summary>
        /// Whether a piece of the ribbon goes from the step before Slot (the last one for the first) to Slot.
        /// </summary>
        public bool HasPiece(int Slot)
        {
            return ArrayIsUsed[Slot] && ArrayIsUsed[GetPreviousSlot(Slot)];
        }

        public static int GetPreviousSlot(int Slot)
        {
            if (Slot == 0)
            {
                return StepCount - 1;
            }

            return Slot - 1;
        }

        public Vector3 GetRoot(int Slot)
        {
            return ArrayRoot[Slot];
        }

        public Vector3 GetTip(int Slot)
        {
            return ArrayTip[Slot];
        }

        /// <summary>
        /// How brightly a step draws, as the game's 8-bit alpha (128 adds the colour once).
        /// </summary>
        public int GetAlpha(int Slot)
        {
            return (byte)ArrayAlpha[Slot];
        }

        public bool IsUsed(int Slot)
        {
            return ArrayIsUsed[Slot];
        }

        public Color RootColor
        {
            get
            {
                return _RootColor;
            }
        }

        public Color TipColor
        {
            get
            {
                return _TipColor;
            }
        }
    }
}
