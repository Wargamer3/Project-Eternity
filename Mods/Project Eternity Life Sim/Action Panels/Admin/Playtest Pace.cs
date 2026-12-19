using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How fast the world runs while a playtest runs: paused, stepped one tick at a time, slowed down or sped up. During a run the
    // world advances in fixed ticks, as many per frame as the speed asks for, so a rerun plays the same ticks whatever the frame rate.
    // The editor turns it on for the run; the rest of the time the world runs once per frame at the real frame time.
    public sealed class PlaytestPace
    {
        public const double StepSeconds = 1d / 60d;
        const int NormalSpeedIndex = 2;
        // More ticks than this in one frame are dropped, so a slow frame slows the run instead of stalling the editor.
        const int MaxTicksPerFrame = 16;

        static readonly double[] ArraySpeeds;

        public bool Active;
        public bool Paused;
        int SpeedIndex;
        int PendingSteps;
        // Run time not yet spent on a whole tick.
        double PendingSeconds;
        // How many times the simulation runs this frame, with which frame time, and the seconds it advanced in all.
        public int RunCount;
        public GameTime SimulationTime;
        public double SimulatedSeconds;

        static PlaytestPace()
        {
            ArraySpeeds = new double[] { .25d, .5d, 1d, 2d, 4d, 8d };
        }

        public PlaytestPace()
        {
            SpeedIndex = NormalSpeedIndex;
            SimulationTime = new GameTime();
        }

        // Decides how the simulation runs this frame.
        public void BeginFrame(GameTime RealTime)
        {
            RunCount = 1;
            SimulationTime = RealTime;
            if (!Active)
            {
                SimulatedSeconds = RealTime.ElapsedGameTime.TotalSeconds;
                return;
            }
            SimulationTime = new GameTime(RealTime.TotalGameTime, TimeSpan.FromSeconds(StepSeconds));
            if (Paused)
            {
                RunCount = 0;
                if (PendingSteps > 0)
                {
                    PendingSteps--;
                    RunCount = 1;
                }
            }
            else
            {
                PendingSeconds += RealTime.ElapsedGameTime.TotalSeconds * GetSpeed();
                RunCount = Convert.ToInt32(Math.Floor(PendingSeconds / StepSeconds));
                if (RunCount > MaxTicksPerFrame)
                {
                    RunCount = MaxTicksPerFrame;
                    PendingSeconds = 0d;
                }
                else
                {
                    PendingSeconds -= RunCount * StepSeconds;
                }
            }
            SimulatedSeconds = RunCount * StepSeconds;
        }

        // Back to the real frame time when the run ends.
        public void Reset()
        {
            Active = false;
            Paused = false;
            PendingSteps = 0;
            PendingSeconds = 0d;
            SpeedIndex = NormalSpeedIndex;
        }

        public string TogglePause()
        {
            Paused = !Paused;
            PendingSteps = 0;
            if (Paused)
            {
                return "Playtest paused. Step advances one tick.";
            }
            return "Playtest resumed at " + GetSpeedLabel() + ".";
        }

        // Pauses and runs one more tick.
        public string Step()
        {
            Paused = true;
            PendingSteps++;
            return "Stepped " + Math.Round(StepSeconds * 1000d) + " ms.";
        }

        public string ChangeSpeed(int Step)
        {
            SpeedIndex = Math.Clamp(SpeedIndex + Step, 0, ArraySpeeds.Length - 1);
            return "Playtest speed " + GetSpeedLabel() + ".";
        }

        public double GetSpeed()
        {
            return ArraySpeeds[SpeedIndex];
        }

        public string GetSpeedLabel()
        {
            return "Speed " + GetSpeed().ToString("0.##") + "x";
        }
    }
}
