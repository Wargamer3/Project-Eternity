using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The damage numbers of the frame sheet: DamageScoreMons, the eight numbers HitScoreSet puts where Max's hits land on the monsters (taken
    /// in turn), each digit bouncing up and down once, or the no damage and guard labels; and DamageScore2, Max's own damage, jumping up from
    /// above his head in red and falling away.
    /// </summary>
    public class ActionDamageScores
    {
        public const int MonsterScoreCount = 8;

        private const int DigitWidth = 12;
        private const int DigitHeight = 17;
        private const int DigitU = 0;
        private const int DigitV = 202;
        private const int PlayerDigitU = 78;
        private const int PlayerDigitV = 162;
        private const int PlayerDigitWidth = 14;
        private const int PlayerDigitHeight = 19;
        private const int PhaseNone = 0;
        private const int PhaseAppear = 1;
        private const int PhaseFade = 2;
        private const int PhaseHold = 3;

        /// <summary>
        /// no_score_uv and guard_score_uv of the English pictures (LanguageCode 1).
        /// </summary>
        private static readonly Rectangle NoDamageSource = new Rectangle(94, 184, 66, 18);
        private static readonly Rectangle GuardSource = new Rectangle(330, 192, 54, 16);

        private readonly Vector3[] ArrayScorePosition;
        private readonly string[] ArrayScoreText;
        private readonly float[,] ArrayBounce;
        private readonly int[] ArrayScoreAlpha;
        private readonly int[] ArrayScorePhase;
        private readonly Rectangle[] ArrayScoreSprite;
        private readonly bool[] ArrayScoreHeal;
        private int NextScore;

        private string PlayerText;
        private int PlayerPhase;
        private float PlayerProgress;
        private float PlayerAlpha;
        private float PlayerHeight;
        private int PlayerOffset;

        public ActionDamageScores()
        {
            ArrayScorePosition = new Vector3[MonsterScoreCount];
            ArrayScoreText = new string[MonsterScoreCount];
            ArrayBounce = new float[MonsterScoreCount, 12];
            ArrayScoreAlpha = new int[MonsterScoreCount];
            ArrayScorePhase = new int[MonsterScoreCount];
            ArrayScoreSprite = new Rectangle[MonsterScoreCount];
            ArrayScoreHeal = new bool[MonsterScoreCount];
            Clear();
        }

        public void Clear()
        {
            for (int S = 0; S < MonsterScoreCount; ++S)
            {
                ArrayScorePhase[S] = PhaseNone;
                ArrayScoreText[S] = string.Empty;
                ArrayScoreSprite[S] = Rectangle.Empty;
            }

            NextScore = 0;
            PlayerText = string.Empty;
            PlayerPhase = PhaseNone;
            PlayerProgress = 0f;
            PlayerAlpha = 0f;
            PlayerHeight = 0f;
            PlayerOffset = 0;
        }

        /// <summary>
        /// HitScoreSet(HIT_SCORE_DAMAGE): the damage a monster took where the hit landed.
        /// </summary>
        public void SetMonsterDamage(Vector3 HitPosition, int Damage)
        {
            SetMonsterScore(HitPosition, Damage, false);
        }

        /// <summary>
        /// A number over a monster, in green for the life it gets back.
        /// </summary>
        public void SetMonsterScore(Vector3 HitPosition, int Damage, bool IsHeal)
        {
            int S = NextScore;
            ArrayScoreHeal[S] = IsHeal;
            ArrayScorePosition[S] = HitPosition;
            ArrayScoreAlpha[S] = 0;
            ArrayScorePhase[S] = PhaseAppear;
            ArrayScoreSprite[S] = Rectangle.Empty;
            ArrayScoreText[S] = Damage.ToString(CultureInfo.InvariantCulture);
            for (int D = 0; D < ArrayScoreText[S].Length && D < ArrayBounce.GetLength(1); ++D)
            {
                ArrayBounce[S, D] = MathHelper.Pi;
            }

            AdvanceScore();
        }

        /// <summary>
        /// HitScoreSet(HIT_SCORE_NO_DAMAGE or HIT_SCORE_GUARD): a hit that did nothing, guarded or not.
        /// </summary>
        public void SetMonsterNoDamage(Vector3 HitPosition, bool IsGuarded)
        {
            int S = NextScore;
            ArrayScorePosition[S] = HitPosition;
            ArrayScoreAlpha[S] = 0;
            ArrayScorePhase[S] = PhaseAppear;
            ArrayScoreText[S] = string.Empty;
            ArrayBounce[S, 0] = MathHelper.Pi;
            ArrayScoreSprite[S] = NoDamageSource;
            if (IsGuarded)
            {
                ArrayScoreSprite[S] = GuardSource;
            }

            AdvanceScore();
        }

        private void AdvanceScore()
        {
            if (NextScore == MonsterScoreCount - 1)
            {
                NextScore = 0;
            }
            else
            {
                ++NextScore;
            }
        }

        /// <summary>
        /// DamageScore2.SetValue(0, damage, height): Max's damage, shown twice Height above his feet.
        /// </summary>
        public void SetPlayerDamage(int Damage, float Height)
        {
            PlayerAlpha = 0f;
            PlayerText = Damage.ToString(CultureInfo.InvariantCulture);
            PlayerPhase = PhaseAppear;
            PlayerOffset = 0;
            PlayerHeight = 2f * Height;
            PlayerProgress = 0f;
        }

        public void Step()
        {
            for (int S = 0; S < MonsterScoreCount; ++S)
            {
                if (ArrayScorePhase[S] == PhaseNone)
                {
                    continue;
                }

                if (ArrayScoreSprite[S] != Rectangle.Empty)
                {
                    StepSprite(S);
                }
                else
                {
                    StepDigits(S);
                }
            }

            StepPlayer();
        }

        private void StepSprite(int S)
        {
            if (ArrayScorePhase[S] == PhaseAppear)
            {
                ArrayBounce[S, 0] -= MathHelper.Pi / 8f;
                if (ArrayBounce[S, 0] < -MathHelper.Pi)
                {
                    ArrayBounce[S, 0] = -MathHelper.Pi;
                    ArrayScorePhase[S] = PhaseFade;
                }

                if (ArrayScoreAlpha[S] < 0x80)
                {
                    ArrayScoreAlpha[S] += 0xC;
                }
            }

            if (ArrayScorePhase[S] == PhaseFade)
            {
                ArrayScoreAlpha[S] -= 4;
                if (ArrayScoreAlpha[S] < 0)
                {
                    ArrayScorePhase[S] = PhaseNone;
                }
            }
        }

        private void StepDigits(int S)
        {
            int Length = Math.Min(ArrayScoreText[S].Length, ArrayBounce.GetLength(1));
            if (ArrayScorePhase[S] == PhaseAppear)
            {
                for (int D = 0; D < Length; ++D)
                {
                    ArrayBounce[S, D] -= MathHelper.Pi / (10f + 2f * D);
                    if (ArrayBounce[S, D] < -MathHelper.Pi)
                    {
                        ArrayBounce[S, D] = -MathHelper.Pi;
                        if (D == Length - 1)
                        {
                            ArrayScorePhase[S] = PhaseFade;
                        }
                    }
                }

                if (ArrayScoreAlpha[S] < 0x80)
                {
                    ArrayScoreAlpha[S] += 6;
                }
            }

            if (ArrayScorePhase[S] == PhaseFade)
            {
                ArrayScoreAlpha[S] -= 6;
                if (ArrayScoreAlpha[S] < 0)
                {
                    ArrayScorePhase[S] = PhaseNone;
                }
            }
        }

        /// <summary>
        /// CDamageScore2::Step: a jump over 10 ticks, a hold of 20 and a fall of 8.
        /// </summary>
        private void StepPlayer()
        {
            if (PlayerPhase == PhaseNone)
            {
                return;
            }

            if (PlayerPhase == PhaseAppear)
            {
                PlayerProgress += 0.1f;
                PlayerAlpha += 0.1f;
                PlayerOffset = (int)(64f * Math.Sin(-(MathHelper.Pi - MathHelper.PiOver4) * PlayerProgress));
                if (PlayerProgress > 1f)
                {
                    PlayerPhase = PhaseHold;
                    PlayerProgress = 0f;
                    PlayerAlpha = 1f;
                }
            }

            if (PlayerPhase == PhaseHold)
            {
                PlayerProgress += 0.05f;
                if (PlayerProgress > 1f)
                {
                    PlayerPhase = PhaseFade;
                    PlayerProgress = 0f;
                }
            }

            if (PlayerPhase == PhaseFade)
            {
                PlayerProgress += 0.125f;
                PlayerAlpha -= 0.125f;
                PlayerOffset += (int)(8f * PlayerProgress);
                if (PlayerProgress > 1f)
                {
                    PlayerPhase = PhaseNone;
                    PlayerAlpha = 0f;
                }
            }
        }

        /// <summary>
        /// Every number on the game's screen; Max's stands over PlayerPosition (his frame's place).
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface, Matrix View, Matrix Projection, Vector3 PlayerPosition)
        {
            Interface.Begin(g, false);
            if (PlayerPhase != PhaseNone && PlayerText.Length > 0)
            {
                Vector3 Screen = BrightSky2Interface.ProjectToScreen(PlayerPosition + new Vector3(0f, PlayerHeight, 0f), View, Projection);
                if (Screen.Z >= 0f && Screen.Z <= 1f)
                {
                    Color DigitColor = BrightSkyInterface.GetColor(220, 96, 96, (int)(128f * PlayerAlpha));
                    for (int D = 0; D < PlayerText.Length; ++D)
                    {
                        int Digit = PlayerText[D] - '0';
                        int X = (int)Screen.X - PlayerText.Length * PlayerDigitWidth / 2 + D * PlayerDigitWidth;
                        int Y = (int)Screen.Y + PlayerOffset;
                        Interface.DrawStretch(g, Interface.FrameSheet, X, Y, PlayerDigitWidth, PlayerDigitHeight, PlayerDigitU + Digit * 12, PlayerDigitV, 12, 17, DigitColor);
                    }
                }
            }

            for (int S = 0; S < MonsterScoreCount; ++S)
            {
                if (ArrayScorePhase[S] == PhaseNone)
                {
                    continue;
                }

                Vector3 Screen = BrightSky2Interface.ProjectToScreen(ArrayScorePosition[S], View, Projection);
                if (Screen.Z < 0f || Screen.Z > 1f)
                {
                    continue;
                }

                Color ScoreColor = BrightSkyInterface.GetAlpha(Math.Max(0, ArrayScoreAlpha[S]));
                if (ArrayScoreSprite[S] != Rectangle.Empty)
                {
                    Rectangle Source = ArrayScoreSprite[S];
                    int Y = (int)Screen.Y + (int)(12f * Math.Sin(ArrayBounce[S, 0]));
                    Interface.DrawRect(g, Interface.FrameSheet, (int)Screen.X, Y, Source.Width, Source.Height, Source.X, Source.Y, ScoreColor);
                    continue;
                }

                if (ArrayScoreHeal[S])
                {
                    ScoreColor = BrightSkyInterface.GetColor(64, 128, 96, Math.Max(0, ArrayScoreAlpha[S]));
                }

                string Text = ArrayScoreText[S];
                int Length = Math.Min(Text.Length, ArrayBounce.GetLength(1));
                for (int D = 0; D < Length; ++D)
                {
                    int Digit = Text[D] - '0';
                    int X = (int)Screen.X - Length * DigitWidth / 2 + D * DigitWidth;
                    int Y = (int)Screen.Y + (int)(48f * Math.Sin(ArrayBounce[S, D]));
                    Interface.DrawRect(g, Interface.FrameSheet, X, Y, DigitWidth, DigitHeight, DigitU + Digit * DigitWidth, DigitV, ScoreColor);
                }
            }

            g.End();
        }
    }
}
