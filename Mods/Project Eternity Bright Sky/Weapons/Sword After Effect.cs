using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Dark Cloud 2's sword trail (CSWordAfterEffect, SetSwordBlurEffect: 12 points, 8 divisions). Started between two frames of the
    /// weapon, it lays where they stand each tick in a ring of PointCapacity points, newest first; after its hold it fades by 1 / fade ticks a
    /// tick. CreatSmoothPassSW turns the ring into a Catmull-Rom curve of Division - 1 points a piece for each frame, and Draw shows Length x
    /// alpha of them, newest first, as a strip that fades along its length.
    /// </summary>
    public class SwordAfterEffect
    {
        public const int PointCapacity = 12;
        public const int Division = 8;

        private readonly Vector3[] ArrayPoint0;
        private readonly Vector3[] ArrayPoint1;
        private readonly Vector3[] ArraySmooth0;
        private readonly Vector3[] ArraySmooth1;
        private readonly int[] ArrayControl;

        public string Frame0;
        public string Frame1;
        private int PointCount;
        private int WriteIndex;
        private int HeadIndex;
        private int _SmoothCount;
        private bool _IsActive;
        private int _Length;
        private int HoldTicks;
        private float _Alpha;
        private float FadeSpeed;

        /// <summary>
        /// The cell of the trail texture the strip shows, in pixels (SetTexture(u, v, w, h)).
        /// </summary>
        public int TextureU;
        public int TextureV;
        public int TextureWidth;
        public int TextureHeight;

        public bool IsActive
        {
            get
            {
                return _IsActive;
            }
        }

        public int SmoothCount
        {
            get
            {
                return _SmoothCount;
            }
        }

        public int Length
        {
            get
            {
                return _Length;
            }
        }

        public float Alpha
        {
            get
            {
                return _Alpha;
            }
        }

        public SwordAfterEffect()
        {
            ArrayPoint0 = new Vector3[PointCapacity];
            ArrayPoint1 = new Vector3[PointCapacity];
            ArraySmooth0 = new Vector3[PointCapacity * (Division + 2)];
            ArraySmooth1 = new Vector3[PointCapacity * (Division + 2)];
            ArrayControl = new int[4];
            Frame0 = string.Empty;
            Frame1 = string.Empty;
            PointCount = 0;
            WriteIndex = PointCapacity - 1;
            HeadIndex = PointCapacity - 1;
            _SmoothCount = 0;
            _IsActive = false;
            _Length = 0x20;
            HoldTicks = 0;
            _Alpha = 0f;
            FadeSpeed = 0f;
            TextureU = 0;
            TextureV = 0;
            TextureWidth = 64;
            TextureHeight = 32;
        }

        /// <summary>
        /// StartEffect: a new trail between the two frames, at full strength.
        /// </summary>
        public void Start(string Frame0, string Frame1, int Length, int FadeTicks, int HoldTicks)
        {
            this.Frame0 = Frame0;
            this.Frame1 = Frame1;
            _Length = Length;
            this.HoldTicks = HoldTicks;
            _IsActive = true;
            _Alpha = 1f;
            FadeSpeed = 1f / FadeTicks;
            _SmoothCount = 0;
            PointCount = 0;
            WriteIndex = PointCapacity - 1;
            HeadIndex = PointCapacity - 1;
        }

        public void Clear()
        {
            _IsActive = false;
            Frame0 = string.Empty;
            Frame1 = string.Empty;
        }

        /// <summary>
        /// Step: lays where the two frames stand now, then holds or fades. CreatPointList follows it on the same tick.
        /// </summary>
        public void Step(Vector3 Position0, Vector3 Position1)
        {
            if (!_IsActive)
            {
                return;
            }

            ArrayPoint0[WriteIndex] = Position0;
            ArrayPoint1[WriteIndex] = Position1;
            HeadIndex = WriteIndex;
            if (PointCount < PointCapacity)
            {
                ++PointCount;
            }

            --WriteIndex;
            if (WriteIndex < 0)
            {
                WriteIndex = PointCapacity - 1;
            }

            if (HoldTicks > 0)
            {
                --HoldTicks;
            }
            else
            {
                _Alpha -= FadeSpeed;
                if (_Alpha <= 0f)
                {
                    _IsActive = false;
                }
            }

            if (_IsActive && PointCount > 0)
            {
                _SmoothCount = CreateSmoothPass(ArraySmooth0, ArrayPoint0);
                CreateSmoothPass(ArraySmooth1, ArrayPoint1);
            }
        }

        public Vector3 GetSmooth0(int Point)
        {
            return ArraySmooth0[Point];
        }

        public Vector3 GetSmooth1(int Point)
        {
            return ArraySmooth1[Point];
        }

        /// <summary>
        /// CreatSmoothPassSW: for each piece between following points of the ring, from the newest, a Catmull-Rom curve through the points
        /// around it (the first and last pieces repeat their end point) sampled at t = 0, 1 / (Division - 1), ... while t stays under
        /// 1 - 1 / (Division - 1). Nothing under 3 points.
        /// </summary>
        private int CreateSmoothPass(Vector3[] ArraySmooth, Vector3[] ArrayRing)
        {
            if (PointCount < 3)
            {
                return 0;
            }

            int Written = 0;
            for (int S = 0; S < PointCount - 1; ++S)
            {
                if (S > 0 && S < PointCount - 2)
                {
                    ArrayControl[0] = S - 1;
                    ArrayControl[1] = S;
                    ArrayControl[2] = S + 1;
                    ArrayControl[3] = S + 2;
                }
                else
                {
                    if (S <= 0)
                    {
                        ArrayControl[0] = 0;
                        ArrayControl[1] = 0;
                        ArrayControl[2] = 1;
                        ArrayControl[3] = 2;
                    }

                    if (S >= PointCount - 2)
                    {
                        ArrayControl[0] = S - 1;
                        ArrayControl[1] = S;
                        ArrayControl[2] = S + 1;
                        ArrayControl[3] = S + 1;
                    }
                }

                for (int C = 0; C < 4; ++C)
                {
                    ArrayControl[C] += HeadIndex;
                    if (ArrayControl[C] >= PointCapacity)
                    {
                        ArrayControl[C] -= PointCapacity;
                    }

                    if (ArrayControl[C] < 0)
                    {
                        ArrayControl[C] += PointCapacity;
                    }
                }

                Vector3 P0 = ArrayRing[ArrayControl[0]];
                Vector3 P1 = ArrayRing[ArrayControl[1]];
                Vector3 P2 = ArrayRing[ArrayControl[2]];
                Vector3 P3 = ArrayRing[ArrayControl[3]];

                float T = 0f;
                float TStep = 1f / (Division - 1f);
                while (T < 1f - TStep && Written < ArraySmooth.Length)
                {
                    float T2 = T * T;
                    float T3 = T * T2;
                    float W0 = -0.5f * T3 + T2 - 0.5f * T;
                    float W1 = 1.5f * T3 - 2.5f * T2 + 1f;
                    float W2 = -1.5f * T3 + 2f * T2 + 0.5f * T;
                    float W3 = 0.5f * T3 - 0.5f * T2;
                    ArraySmooth[Written] = P0 * W0 + P1 * W1 + P2 * W2 + P3 * W3;
                    T += TStep;
                    ++Written;
                }
            }

            return Written;
        }
    }
}
