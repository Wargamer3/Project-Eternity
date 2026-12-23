using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An event battle (ebattle.cpp), such as the Killer Snake's on the Wise Owl Forest's floor 9: buttons slide along a bar toward a mark while
    /// Toan plays a row of motions, and each must be pressed as it crosses the mark.
    /// The intro (EB_INTRO_START, EB_INTRO_LOOP) wipes the bar in from the right over 100 frames with a blinking caution sign, ticking every
    /// 8 frames. EB_INIT sets the speed the buttons slide at (4 units a frame times its factor), EB_SET_MOTION the motions the battle lasts
    /// (each as many frames as its cfg keys take at its speed) and EB_SET_KEY each button, at a motion frame of those motions.
    /// Each frame (EB_LOOP) a button is live from 16 units before the mark to 48 after it, and "cool" within 24 after it; its buttons are
    /// gathered as pressed and once all are down it is answered (sound 10 when cool, else 9). A wrong button on the live key, any button with
    /// no key live or a key gone past unanswered fails: the music fades over 40 frames and the result (-1) blinks for 80 frames.
    /// Reaching the last frame plays the fanfare (special 47) and shows the result for 160 frames: 2 when every answer was cool, else 1.
    /// The music starts fading 100 frames before the end.
    /// Its sprites are the ebat sheets (img/ebat.pak): ebat holds the buttons and the spark, ebat2 the caution sign, the results and the words.
    /// </summary>
    public class DungeonEventBattle
    {
        public const int ResultRunning = 0;
        public const int ResultFailed = -1;
        public const int ResultCleared = 1;
        public const int ResultCool = 2;

        public const string ButtonSheetName = "ebat";
        public const string WordSheetName = "ebat2";

        private const float BaseSpeed = 4f;
        private const int MaximumKeys = 64;
        private const int MaximumMode = 5;
        private const int EarlyModeBase = 6;
        private const int EarlyModeShift = 6;
        private const float EarlyMargin = 16f;
        private const float LiveAfter = 48f;
        private const float CoolAfter = 24f;
        private const float LiveBefore = -16f;
        private const int IntroFrames = 100;
        private const int IntroBlinkShift = 2;
        private const int IntroTickFrames = 8;
        private const int FailFinishFrames = 80;
        private const int EndFinishFrames = 160;
        private const int FailFadeFrames = 40;
        private const int EndFadeFrames = 100;
        private const int OkFrames = 30;
        private const int OkBlinkFrames = 3;
        private const int ScaleUpFrames = 5;
        private const float ScaleStep = 0.2f;

        /// <summary>
        /// The game's 2D screen is 640 by 480 (SCREEN_HALF_HEIGHT 240 centres the words); the bar, the mark and the buttons stand at 320 down.
        /// The wipe's draw_rect is 448 high, but only its x is read.
        /// </summary>
        private const int ScreenWidth = 640;
        private const int ScreenHalfHeight = 240;
        private const int BarY = 320;
        private const int BarHeight = 32;
        private const int LeftEdgeX = 168;
        private const int LeftEdgeWidth = 64;
        private const int RightEdgeX = 192;
        private const int RightEdgeWidth = 16;
        private const int MarkX = 200;
        private const int ButtonSize = 32;
        private const int OkBottom = 318;
        private const int SparkShift = 0x18;
        private const int SparkBottom = 0x160;
        private const int SparkGap = 2;
        private const int SparkCount = 8;
        private const float SparkSpread = 2f;

        public const int SoundIntroTick = 8;
        public const int SoundHit = 9;
        public const int SoundHitCool = 10;
        public const int SpecialFanfare = 0x2F;

        public const int PadTriangle = 0x10;
        public const int PadCircle = 0x20;
        public const int PadCross = 0x40;
        public const int PadSquare = 0x80;
        public const int PadUp = 0x1000;
        public const int PadRight = 0x2000;
        public const int PadDown = 0x4000;
        public const int PadLeft = 0x8000;

        private static readonly Rectangle CautionTexel = new Rectangle(256, 0, 56, 56);
        private static readonly Rectangle FailedTexel = new Rectangle(0, 0x50, 0x92, 0x3C);
        private static readonly Rectangle CoolTexel = new Rectangle(0, 0, 0x100, 0x46);
        private static readonly Rectangle ClearedTexel = new Rectangle(0, 0x92, 0xB8, 0x40);
        private static readonly Rectangle OkTexel = new Rectangle(0, 0xD0, 0x1A, 0x10);
        private static readonly Rectangle CoolWordTexel = new Rectangle(0, 0xE0, 0x28, 0x10);
        private static readonly Rectangle SparkTexel = new Rectangle(0x20, 0x60, 0x20, 0x20);
        private static readonly Vector2[] ArraySparkDirection =
        {
            new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f),
            new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(-1f, -1f),
        };

        /// <summary>
        /// The motions the battle lasts, by their cfg keys (EB_MOTION).
        /// </summary>
        public readonly List<MonsterMotion> ListMotion;

        /// <summary>
        /// The buttons to press (EB_KEY).
        /// </summary>
        public readonly List<DungeonEventBattleKey> ListKey;

        public bool IsIntroRunning;
        public bool IsRunning;
        public int IntroCount;
        public int Count;
        public int EndCount;
        public int FinishCount;
        public int Result;
        public int AnsweredCount;
        public bool IsAllCool;
        public float Speed;

        /// <summary>
        /// EB_FINISH_SOUND: whether the music fades before the end and the fanfare plays at it.
        /// </summary>
        public bool FadesMusic;
        public bool PlaysFanfare;

        /// <summary>
        /// The music fade the battle asks for this frame, in frames, or 0.
        /// </summary>
        public int MusicFadeFrames;

        private int OkCount;
        private bool IsOkCool;
        private int OkKey;

        public DungeonEventBattle()
        {
            ListMotion = new List<MonsterMotion>();
            ListKey = new List<DungeonEventBattleKey>();
            Exit();
            Speed = BaseSpeed;
            FadesMusic = true;
            PlaysFanfare = true;
        }

        /// <summary>
        /// EBInitIntro: the bar starts wiping in.
        /// </summary>
        public void StartIntro()
        {
            IntroCount = 0;
            IsIntroRunning = true;
        }

        /// <summary>
        /// EBIntroLoop, once a frame: true once the intro has gone its 100 frames (or is not running). The tick sounds every 8 frames.
        /// </summary>
        public bool UpdateIntro(DungeonSounds Sounds)
        {
            if (!IsIntroRunning)
            {
                return true;
            }

            // EBDraw plays the tick, on the frames the count is a multiple of 8 when drawn.
            if (IntroCount % IntroTickFrames == 0 && Sounds != null)
            {
                Sounds.Play(SoundIntroTick);
            }

            ++IntroCount;
            return IntroCount > IntroFrames;
        }

        /// <summary>
        /// EBInit: the speed and a fresh battle, with no motion nor key yet.
        /// </summary>
        public void Initialize(float SpeedFactor)
        {
            Count = 0;
            ListKey.Clear();
            ListMotion.Clear();
            Speed = BaseSpeed * SpeedFactor;
            EndCount = 0;
            AnsweredCount = 0;
            FinishCount = 0;
            Result = ResultRunning;
            OkCount = 0;
            OkKey = -1;
            IsOkCool = false;
            FadesMusic = true;
            PlaysFanfare = true;
            MusicFadeFrames = 0;
        }

        /// <summary>
        /// EBSetMotion: the motions the battle lasts, each (end - start) / speed frames. The battle starts.
        /// </summary>
        public void SetMotions(List<MonsterMotion> ListBattleMotion)
        {
            ListMotion.Clear();
            ListMotion.AddRange(ListBattleMotion);
            foreach (MonsterMotion ActiveMotion in ListMotion)
            {
                EndCount += GetMotionFrames(ActiveMotion);
            }

            IsRunning = true;
            IsAllCool = true;
        }

        /// <summary>
        /// EBSetKey: a button reaching the mark at a motion frame (a cfg frame of one of the battle's motions), lit early by its mode (0 to 5).
        /// </summary>
        public void AddKey(float Time, int Buttons, int Mode)
        {
            if (ListKey.Count >= MaximumKeys)
            {
                return;
            }

            float KeyFrame = 0f;
            foreach (MonsterMotion ActiveMotion in ListMotion)
            {
                if (Time >= ActiveMotion.Start && Time < ActiveMotion.End)
                {
                    KeyFrame += (Time - ActiveMotion.Start) / ActiveMotion.Speed;
                    break;
                }

                KeyFrame += GetMotionFrames(ActiveMotion);
            }

            ListKey.Add(new DungeonEventBattleKey((int)KeyFrame, Buttons, Math.Min(Mode, MaximumMode)));
        }

        /// <summary>
        /// EBExit: no battle nor intro runs.
        /// </summary>
        public void Exit()
        {
            IsRunning = false;
            IsIntroRunning = false;
            IntroCount = 0;
            FinishCount = 0;
            OkCount = 0;
            OkKey = -1;
        }

        /// <summary>
        /// EBLoop, once a frame with the buttons pressed this frame: 0 while it runs, then its result once its result has shown (1 when no
        /// battle runs).
        /// </summary>
        public int Update(int PadDownBits, DungeonSounds Sounds)
        {
            MusicFadeFrames = 0;
            if (!IsRunning)
            {
                return ResultCleared;
            }

            if (FinishCount > 0)
            {
                if (FinishCount == 1)
                {
                    Exit();
                    return Result;
                }

                --FinishCount;
                return ResultRunning;
            }

            DungeonEventBattleKey ActiveKey = null;
            int ActiveKeyIndex = -1;
            bool IsCool = false;
            for (int K = 0; K < ListKey.Count; ++K)
            {
                DungeonEventBattleKey ActiveCheckedKey = ListKey[K];
                float Distance = (Count - ActiveCheckedKey.Frame) * Speed;
                int Early = 0;
                if (ActiveCheckedKey.Mode > 0)
                {
                    Early = (EarlyModeBase - ActiveCheckedKey.Mode) << EarlyModeShift;
                }

                ActiveCheckedKey.IsHighlighted = false;
                if (Distance > 0f)
                {
                    if (Distance < LiveAfter)
                    {
                        ActiveKey = ActiveCheckedKey;
                        ActiveKeyIndex = K;
                    }
                    else
                    {
                        ActiveCheckedKey.IsPassed = true;
                    }

                    if (Distance < CoolAfter)
                    {
                        IsCool = true;
                    }
                }
                else
                {
                    if (Distance > LiveBefore)
                    {
                        ActiveKey = ActiveCheckedKey;
                        ActiveKeyIndex = K;
                    }

                    if (Early > 0 && Distance <= EarlyMargin - Early)
                    {
                        ActiveCheckedKey.IsHighlighted = true;
                    }
                }
            }

            bool IsFailed = false;
            if (ActiveKey != null)
            {
                ActiveKey.Pressed |= PadDownBits;
                if (ActiveKey.Pressed == ActiveKey.Buttons)
                {
                    if (!ActiveKey.IsHit)
                    {
                        if (Sounds != null)
                        {
                            if (IsCool)
                            {
                                Sounds.Play(SoundHitCool);
                            }
                            else
                            {
                                Sounds.Play(SoundHit);
                            }
                        }

                        OkKey = ActiveKeyIndex;
                        OkCount = OkFrames;
                        IsOkCool = IsCool;
                        IsAllCool &= IsCool;
                        ++AnsweredCount;
                    }

                    ActiveKey.IsHit = true;
                }

                if (ActiveKey.Buttons != (ActiveKey.Buttons | ActiveKey.Pressed))
                {
                    IsFailed = true;
                }
            }
            else if (PadDownBits != 0)
            {
                IsFailed = true;
            }

            foreach (DungeonEventBattleKey ActivePassedKey in ListKey)
            {
                if (!ActivePassedKey.IsPassed)
                {
                    break;
                }

                if (ActivePassedKey.Buttons != ActivePassedKey.Pressed)
                {
                    IsFailed = true;
                }
            }

            if (IsFailed && AnsweredCount < ListKey.Count)
            {
                MusicFadeFrames = FailFadeFrames;
                FinishCount = FailFinishFrames;
                Result = ResultFailed;
                ++Count;
                return ResultRunning;
            }

            if (Count == EndCount - EndFadeFrames && FadesMusic)
            {
                MusicFadeFrames = EndFadeFrames;
            }

            if (Count >= EndCount)
            {
                if (PlaysFanfare && Sounds != null)
                {
                    Sounds.PlaySpecial(SpecialFanfare);
                }

                FinishCount = EndFinishFrames;
                Result = ResultCleared;
                if (IsAllCool)
                {
                    Result = ResultCool;
                }

                return ResultRunning;
            }

            if (OkCount > 0)
            {
                --OkCount;
            }

            ++Count;
            return ResultRunning;
        }

        /// <summary>
        /// EBDraw on the game's 640 by 480 screen: the result once it ends, else the bar (wiping in during the intro, with the caution sign),
        /// the buttons not answered yet and the last answer's word and sparks.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D ButtonSheet, Texture2D WordSheet)
        {
            if (!IsIntroRunning && !IsRunning)
            {
                return;
            }

            if (IsRunning && FinishCount > 0)
            {
                Rectangle ResultTexel = ClearedTexel;
                if (Result < 0)
                {
                    ResultTexel = FailedTexel;
                }
                else if (Result == ResultCool)
                {
                    ResultTexel = CoolTexel;
                }

                if (WordSheet != null && (Result > 0 || (FinishCount >> 2) % 2 != 0))
                {
                    Interface.DrawSprite(g, WordSheet, ScreenWidth / 2 - ResultTexel.Width / 2, ScreenHalfHeight - ResultTexel.Height / 2,
                        ResultTexel.X, ResultTexel.Y, ResultTexel.Width, ResultTexel.Height);
                }

                return;
            }

            if (IsIntroRunning && !IsRunning)
            {
                int Width = Math.Min(ScreenWidth, IntroCount * ScreenWidth / IntroFrames);
                DrawBar(g, Interface, ScreenWidth - Width);
                if (WordSheet != null && (IntroCount >> IntroBlinkShift) % 2 != 0)
                {
                    Interface.DrawSprite(g, WordSheet, ScreenWidth / 2 - CautionTexel.Width / 2, ScreenHalfHeight - CautionTexel.Height / 2,
                        CautionTexel.X, CautionTexel.Y, CautionTexel.Width, CautionTexel.Height);
                }

                return;
            }

            DrawBar(g, Interface, 0);
            if (ButtonSheet == null)
            {
                return;
            }

            for (int K = AnsweredCount; K < ListKey.Count; ++K)
            {
                DungeonEventBattleKey ActiveKey = ListKey[K];
                int X = (int)(MarkX - (Count - ActiveKey.Frame) * Speed);
                DrawButton(g, Interface, ButtonSheet, ActiveKey.Buttons, X, BarY, GetButtonScale(K), ActiveKey.IsHighlighted);
            }

            if (AnsweredCount > 0)
            {
                DungeonEventBattleKey LastKey = ListKey[AnsweredCount - 1];
                DrawOk(g, Interface, ButtonSheet, WordSheet, (int)(MarkX - (Count - LastKey.Frame) * Speed));
            }
        }

        /// <summary>
        /// The bar across the screen (dark blue, 0x40) with the mark's two white strips (0x20), moved right by Shift.
        /// </summary>
        private static void DrawBar(CustomSpriteBatch g, BrightSkyInterface Interface, int Shift)
        {
            Interface.FillBox(g, Shift, BarY, ScreenWidth, BarHeight, BrightSkyInterface.GetPlainColor(0, 0x28, 0xA0, 0x40));
            Interface.FillBox(g, Shift + LeftEdgeX, BarY, LeftEdgeWidth, BarHeight, BrightSkyInterface.GetColor(0xFF, 0xFF, 0xFF, 0x20));
            Interface.FillBox(g, Shift + RightEdgeX, BarY, RightEdgeWidth, BarHeight, BrightSkyInterface.GetColor(0xFF, 0xFF, 0xFF, 0x20));
        }

        /// <summary>
        /// DrawButton: the cell of ebat that shows the buttons (lit when early), off the screen past -32 or 640.
        /// </summary>
        private static void DrawButton(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D ButtonSheet, int Buttons, int X, int Y, float Scale, bool IsEarly)
        {
            if (X < -ButtonSize || X > ScreenWidth)
            {
                return;
            }

            Point Cell = GetButtonCell(Buttons, IsEarly);
            if (Cell.X < 0)
            {
                return;
            }

            int Size = (int)(ButtonSize * Scale);
            int Left = X - ((Size - ButtonSize) >> 1);
            int Top = Y - ((Size - ButtonSize) >> 1);
            Interface.DrawStretchedSprite(g, ButtonSheet, new Rectangle(Left, Top, Size, Size), Cell.X, Cell.Y, ButtonSize, ButtonSize, Color.White);
        }

        /// <summary>
        /// The ebat cell of a button set, or (-1, -1) for a set DrawButton draws nothing for.
        /// </summary>
        public static Point GetButtonCell(int Buttons, bool IsEarly)
        {
            if (IsEarly)
            {
                return new Point(0, 0x60);
            }

            if ((Buttons & PadCircle) != 0)
            {
                return new Point(0, 0);
            }

            if ((Buttons & PadTriangle) != 0)
            {
                return new Point(0x20, 0);
            }

            if ((Buttons & PadSquare) != 0)
            {
                return new Point(0x40, 0);
            }

            if ((Buttons & PadCross) != 0)
            {
                return new Point(0x60, 0);
            }

            if ((Buttons & PadUp) != 0)
            {
                if ((Buttons & PadLeft) != 0)
                {
                    return new Point(0x20, 0x40);
                }

                if ((Buttons & PadRight) != 0)
                {
                    return new Point(0, 0x40);
                }

                return new Point(0, 0x20);
            }

            if ((Buttons & PadLeft) != 0)
            {
                return new Point(0x60, 0x20);
            }

            if ((Buttons & PadRight) != 0)
            {
                return new Point(0x40, 0x20);
            }

            if ((Buttons & PadDown) != 0)
            {
                if ((Buttons & PadLeft) != 0)
                {
                    return new Point(0x60, 0x40);
                }

                if ((Buttons & PadRight) != 0)
                {
                    return new Point(0x40, 0x40);
                }

                return new Point(0x20, 0x20);
            }

            return new Point(-1, -1);
        }

        /// <summary>
        /// draw_ok: for 30 frames after an answer, its word ("ok", or "cool") blinks above the mark and eight sparks fly from the answered button.
        /// </summary>
        private void DrawOk(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D ButtonSheet, Texture2D WordSheet, int X)
        {
            if (OkCount <= 0)
            {
                return;
            }

            Rectangle WordTexel = OkTexel;
            if (IsOkCool)
            {
                WordTexel = CoolWordTexel;
            }

            if (WordSheet != null && (OkCount / OkBlinkFrames) % 2 != 0)
            {
                Interface.DrawSprite(g, WordSheet, MarkX - WordTexel.Width / 2, OkBottom - WordTexel.Height, WordTexel.X, WordTexel.Y, WordTexel.Width, WordTexel.Height);
            }

            int SparkX = X + SparkShift;
            int Alpha = BrightSkyInterface.FullIntensity - (int)((OkFrames - OkCount * 2) * 128.0 / OkFrames);
            if (Alpha <= 0)
            {
                return;
            }

            for (int S = 0; S < SparkCount; ++S)
            {
                Vector2 Offset = Vector2.Normalize(ArraySparkDirection[S]) * (SparkSpread * (OkFrames - OkCount));
                int Left = SparkX + (int)Offset.X - SparkTexel.Width / 2;
                int Top = (int)Offset.Y + SparkBottom - SparkTexel.Height - SparkGap;
                Interface.DrawSprite(g, ButtonSheet, Left, Top, SparkTexel.X, SparkTexel.Y, SparkTexel.Width, SparkTexel.Height, BrightSkyInterface.GetAlpha(Alpha));
            }
        }

        /// <summary>
        /// button_scale: the answered button grows by 0.2 a frame for 5 frames, then shrinks back.
        /// </summary>
        private float GetButtonScale(int Key)
        {
            if (Key != OkKey)
            {
                return 1f;
            }

            int Elapsed = OkFrames - OkCount;
            if (Elapsed < ScaleUpFrames)
            {
                return 1f + ScaleStep * Elapsed;
            }

            if (Elapsed < ScaleUpFrames * 2)
            {
                return 1f + ScaleStep * (ScaleUpFrames * 2 - Elapsed);
            }

            return 1f;
        }

        public static int GetMotionFrames(MonsterMotion ActiveMotion)
        {
            if (ActiveMotion.Speed <= 0f)
            {
                return 0;
            }

            return (int)((ActiveMotion.End - ActiveMotion.Start) / ActiveMotion.Speed);
        }
    }
}
