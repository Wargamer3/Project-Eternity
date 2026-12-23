using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The clock a script shows during a fight or a game (_STOPWATCH, EventTimeDraw): the time spent, or the time left once it has a limit. It counts in
    /// sixtieths of a second.
    /// </summary>
    public class StoryEventStopwatch
    {
        /// <summary>
        /// The first number of _STOPWATCH.
        /// </summary>
        public const int CommandStart = 0;
        public const int CommandStop = 1;
        public const int CommandLimit = 2;
        public const int CommandPlace = 3;

        /// <summary>
        /// How the clock is drawn: over a window, or as the time left before the moon falls.
        /// </summary>
        private const int StyleWindow = 0;
        private const int StyleCountdown = 1;
        private const string CountdownLabel = "MoonFalls";
        private const int CountdownTop = 0x40;
        private const int CountdownLabelTop = 0x40 - 0x18;
        private const int CountdownLabelLeft = -4;
        private const int QuickTime = 7261;
        private const int UnitsPerTick = 2;
        private const int UnitsPerMinute = 3600;
        private const int UnitsPerSecond = 60;
        private const int HighestTime = 0x57E40;
        private const int WindowLeft = 0x10;
        private const int WindowTop = 0x12;
        private const int WindowWidth = 0x9E;
        private const int WindowHeight = 0x36;
        private const int TextColor = 128;

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private bool IsRunning;
        private int ElapsedTime;
        private int Limit;
        private int X;
        private int Y;
        private int Style;

        public StoryEventStopwatch(BrightSky2Interface Interface, MessageWindow Window)
        {
            this.Interface = Interface;
            this.Window = Window;
            Reset();
        }

        public void Reset()
        {
            IsRunning = false;
            ElapsedTime = 0;
            Limit = 0;
            X = 0;
            Y = 0;
            Style = StyleWindow;
        }

        public void Start()
        {
            IsRunning = true;
            ElapsedTime = 0;
        }

        public void Stop()
        {
            IsRunning = false;
        }

        /// <summary>
        /// What the clock showed when it stopped, given to the script: minutes, seconds, hundredths and whether it took two minutes at most.
        /// </summary>
        public void WriteElapsedTime(MonsterScriptMachine Machine, int A)
        {
            Machine.SetInteger(A, ElapsedTime / UnitsPerMinute);
            Machine.SetInteger(A + 1, ElapsedTime % UnitsPerMinute / UnitsPerSecond);
            Machine.SetInteger(A + 2, ElapsedTime % UnitsPerSecond * 100 / UnitsPerSecond);
            int IsQuick = 0;
            if (ElapsedTime < QuickTime)
            {
                IsQuick = 1;
            }

            Machine.SetInteger(A + 3, IsQuick);
        }

        /// <summary>
        /// The countdown takes its limit down; the clock in a window leaves it as it was set.
        /// </summary>
        public int GetTimeLeft()
        {
            if (Style == StyleCountdown)
            {
                return Limit - ElapsedTime;
            }

            return Limit;
        }

        public void SetLimit(int Limit)
        {
            this.Limit = Limit;
        }

        public void SetPlace(int X, int Y, int Style)
        {
            this.X = X;
            this.Y = Y;
            this.Style = Style;
        }

        public void Step()
        {
            if (IsRunning)
            {
                ElapsedTime += UnitsPerTick;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (!IsRunning)
            {
                return;
            }

            int ShownTime = ElapsedTime;
            if (Limit != 0)
            {
                ShownTime = Limit - ElapsedTime;
            }

            ShownTime = Math.Clamp(ShownTime, 0, HighestTime);
            int Minutes = ShownTime / UnitsPerMinute;
            int Seconds = ShownTime % UnitsPerMinute / UnitsPerSecond;
            int Hundredths = ShownTime % UnitsPerSecond * 100 / UnitsPerSecond;
            Interface.Begin(g, false);
            if (Style == StyleWindow)
            {
                Window.DrawVersatile4(g, new Rectangle(X - WindowLeft, Y - WindowTop, WindowWidth, WindowHeight), 1f, TextColor);
            }

            if (Style == StyleCountdown)
            {
                string CountdownText = Minutes.ToString("00") + ":" + Seconds.ToString("00") + ":" + Hundredths.ToString("00");
                Interface.Font.DrawText(g, CountdownText, X, Y + CountdownTop, TextColor, TextColor, TextColor, TextColor);
                Interface.Font.DrawText(g, CountdownLabel, X + CountdownLabelLeft, Y + CountdownLabelTop, TextColor, TextColor, TextColor, TextColor);
            }
            else
            {
                string ClockText = Minutes.ToString("00") + "m" + Seconds.ToString("00") + "s" + Hundredths.ToString("00");
                Interface.Font.DrawText(g, ClockText, X, Y, TextColor, TextColor, TextColor, TextColor);
            }

            g.End();
        }
    }
}
