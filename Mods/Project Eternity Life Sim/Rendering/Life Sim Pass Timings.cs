using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The GPU and CPU time of each pass of the overworld frame, measured while the overlay shows it. A pass opened inside another, such
    // as the trees' cull inside the shadows, keeps its own time, and the outer pass keeps the rest. A GPU time also holds the time the
    // GPU waited for the CPU inside the pass, so a pass that only works on the CPU shows its CPU time in both columns. The update falls
    // between two draws, so its CPU passes, such as the chunk reads, count in the frame drawn before them. A frame slower than
    // SpikeMilliseconds keeps its CPU breakdown on the overlay, to show what froze the game.
    public sealed class LifeSimPassTimings : IDisposable
    {
        public enum Passes
        {
            Shadows,
            Reflection,
            Lights,
            HouseLight,
            GroundMaps,
            LampGlow,
            Occlusion,
            Horizon,
            HorizonSky,
            HorizonGround,
            Roofs,
            Roads,
            RideGuide,
            Towns,
            Ocean,
            Ground,
            TreeCull,
            Trees,
            Leaves,
            Canopy,
            Grass,
            Landmarks,
            Structures,
            People,
            Sky,
            SkyClouds,
            Grids,
            Water,
            Effects,
            Weather,
            Present,
            Streaming,
            ChunkHeader,
            ChunkBody,
            ChunkWeld,
            ForestFill,
            ForestPrepare,
            ChunkView,
            ChunkPhysics,
            ChunkUnload,
            TownLife,
            StructurePieces,
            Physics,
            HouseBakeLoad,
            GroundChunks,
            GroundDetail,
            GroundLight,
            GroundWet,
            GroundVertices,
            GroundDraw,
            HouseBakeStart,
            HouseBakeAdvance,
            HouseBind,
            Characters,
            ChunkMaps,
            Encounters,
            Players,
            Saves,
            // The rest of NavMapGameManager.Update, outside the passes it opens.
            Update
        }

        const int StampCapacity = 512;
        const int NoPass = -1;
        // How much of each new frame the shown times take in, so they settle over about 20 frames.
        const double Smoothing = 0.05;
        const int LineHeight = 16;
        const double SpikeMilliseconds = 100.0;
        // The shortest pass the spike lists.
        const double SpikeShownMilliseconds = 1.0;
        public const int BoxWidth = 260;
        readonly GpuTimer Timer;
        // The passes' names, in the order of their values.
        readonly string[] ArrayPassNames;
        readonly double[] ArrayGpuSmoothed;
        readonly double[] ArrayCpuSmoothed;
        // The CPU time of each pass in the frame being recorded.
        readonly double[] ArrayCpuFrame;
        // The CPU time of each pass in the latest frame slower than SpikeMilliseconds.
        readonly double[] ArraySpikeCpu;
        // The passes opened in the frame being recorded, the latest last.
        readonly int[] ArrayOpenPass;
        readonly Stopwatch CpuClock;
        int OpenCount;
        double LastMark;
        double FrameStart;
        double SmoothedGpuFrame;
        double SmoothedCpuFrame;
        double SpikeLength;
        // The garbage collections counted when the frame began, and those the latest spike went through.
        int FrameStartCollections;
        int FrameStartFullCollections;
        int SpikeCollections;
        int SpikeFullCollections;
        // How long the collections of the latest spike stopped the game.
        double SpikeCollectionPause;
        double SpikeEnd;
        int SpikeCount;
        bool Recording;
        public bool Enabled;

        public LifeSimPassTimings(GraphicsDevice Device)
        {
            ArrayPassNames = Enum.GetNames(typeof(Passes));
            Timer = new GpuTimer(Device, ArrayPassNames.Length, StampCapacity);
            ArrayGpuSmoothed = new double[ArrayPassNames.Length];
            ArrayCpuSmoothed = new double[ArrayPassNames.Length];
            ArrayCpuFrame = new double[ArrayPassNames.Length];
            ArraySpikeCpu = new double[ArrayPassNames.Length];
            ArrayOpenPass = new int[StampCapacity];
            CpuClock = Stopwatch.StartNew();
        }

        // Reads the frames the GPU has finished, then starts recording this one. The CPU frame runs from one call to the next, so it
        // holds the update and everything else the game does between two draws.
        public void BeginFrame()
        {
            if (!Enabled)
            {
                Recording = false;
                return;
            }

            if (Timer.Collect())
            {
                for (int P = 0; P < ArrayGpuSmoothed.Length; P++)
                {
                    ArrayGpuSmoothed[P] += (Timer.GetMilliseconds(P) - ArrayGpuSmoothed[P]) * Smoothing;
                }

                SmoothedGpuFrame += (Timer.FrameMilliseconds - SmoothedGpuFrame) * Smoothing;
            }

            double Now = CpuClock.Elapsed.TotalMilliseconds;
            if (Recording)
            {
                double FrameLength = Now - FrameStart;
                SmoothedCpuFrame += (FrameLength - SmoothedCpuFrame) * Smoothing;
                for (int P = 0; P < ArrayCpuSmoothed.Length; P++)
                {
                    ArrayCpuSmoothed[P] += (ArrayCpuFrame[P] - ArrayCpuSmoothed[P]) * Smoothing;
                }

                if (FrameLength > SpikeMilliseconds)
                {
                    Array.Copy(ArrayCpuFrame, ArraySpikeCpu, ArrayCpuFrame.Length);
                    SpikeLength = FrameLength;
                    SpikeCollections = GC.CollectionCount(0) - FrameStartCollections;
                    SpikeFullCollections = GC.CollectionCount(2) - FrameStartFullCollections;
                    SpikeCollectionPause = 0.0;
                    if (SpikeCollections > 0)
                    {
                        SpikeCollectionPause += CollectionPauseInFrame(GCKind.Ephemeral);
                        SpikeCollectionPause += CollectionPauseInFrame(GCKind.FullBlocking);
                        SpikeCollectionPause += CollectionPauseInFrame(GCKind.Background);
                    }
                    SpikeEnd = Now;
                    SpikeCount++;
                }
            }

            FrameStart = Now;
            FrameStartCollections = GC.CollectionCount(0);
            FrameStartFullCollections = GC.CollectionCount(2);
            LastMark = Now;
            OpenCount = 0;
            Array.Clear(ArrayCpuFrame, 0, ArrayCpuFrame.Length);
            Recording = true;
            Timer.BeginFrame();
        }

        // The pauses of the latest collection of this kind, when it ran in the frame being recorded. A GC's index counts every
        // collection, as the generation 0 count does, so a later index than the frame's starting count belongs to this frame.
        double CollectionPauseInFrame(GCKind Kind)
        {
            GCMemoryInfo LatestCollection = GC.GetGCMemoryInfo(Kind);
            if (LatestCollection.Index <= FrameStartCollections)
            {
                return 0.0;
            }

            double Pause = 0.0;
            foreach (TimeSpan PauseDuration in LatestCollection.PauseDurations)
            {
                Pause += PauseDuration.TotalMilliseconds;
            }

            return Pause;
        }

        public void BeginPass(Passes Pass)
        {
            if (!Recording)
            {
                return;
            }

            MarkCpu();
            ArrayOpenPass[OpenCount] = Convert.ToInt32(Pass);
            OpenCount++;
            Timer.BeginSection(Convert.ToInt32(Pass));
        }

        public void EndPass()
        {
            if (!Recording)
            {
                return;
            }

            MarkCpu();
            OpenCount--;
            Timer.EndSection();
        }

        public void EndFrame()
        {
            if (!Recording)
            {
                return;
            }

            MarkCpu();
            Timer.EndFrame();
        }

        // Opens a pass that only works on the CPU, such as a step of the update. It can open inside a GPU pass or another CPU pass.
        public void BeginCpuPass(Passes Pass)
        {
            if (!Recording)
            {
                return;
            }

            MarkCpu();
            ArrayOpenPass[OpenCount] = Convert.ToInt32(Pass);
            OpenCount++;
        }

        public void EndCpuPass()
        {
            if (!Recording)
            {
                return;
            }

            MarkCpu();
            OpenCount--;
        }

        // Opens a CPU pass on the timings of the device the game draws with, for update code that holds no device.
        public static void BeginUpdatePass(Passes Pass)
        {
            if (GameScreen.GraphicsDevice != null)
            {
                LifeSimRenderResources.Get(GameScreen.GraphicsDevice).PassTimings.BeginCpuPass(Pass);
            }
        }

        public static void EndUpdatePass()
        {
            if (GameScreen.GraphicsDevice != null)
            {
                LifeSimRenderResources.Get(GameScreen.GraphicsDevice).PassTimings.EndCpuPass();
            }
        }

        // Gives the CPU time since the last mark to the latest pass opened.
        void MarkCpu()
        {
            double Now = CpuClock.Elapsed.TotalMilliseconds;
            if (OpenCount > 0)
            {
                ArrayCpuFrame[ArrayOpenPass[OpenCount - 1]] += Now - LastMark;
            }

            LastMark = Now;
        }

        // Lists the frame's GPU and CPU time, every pass that takes at least a hundredth of a millisecond on either, from X and Y down, and
        // the frame's time no pass held. Below them, lists the CPU passes of the latest spike and its time no pass held. Returns the height
        // it took.
        public int Draw(CustomSpriteBatch g, int X, int Y)
        {
            int Lines = 3;
            for (int P = 0; P < ArrayPassNames.Length; P++)
            {
                if (Shown(P))
                {
                    Lines++;
                }
            }

            if (SpikeCount > 0)
            {
                Lines += 3;
                for (int P = 0; P < ArrayPassNames.Length; P++)
                {
                    if (ArraySpikeCpu[P] >= SpikeShownMilliseconds)
                    {
                        Lines++;
                    }
                }
            }

            if (GameScreen.sprPixel != null)
            {
                g.Draw(GameScreen.sprPixel, new Rectangle(X - 6, Y - 4, BoxWidth, Lines * LineHeight + 8), new Color(0, 0, 0, 170));
            }

            TextHelper.DrawText(g, "GPU  " + SmoothedGpuFrame.ToString("0.00") + " ms   CPU  " + SmoothedCpuFrame.ToString("0.00") + " ms", new Vector2(X, Y), Color.White);
            TextHelper.DrawText(g, "Pass   GPU / CPU", new Vector2(X + 10, Y + LineHeight), Color.LightGray);
            int Line = 2;
            for (int P = 0; P < ArrayPassNames.Length; P++)
            {
                if (!Shown(P))
                {
                    continue;
                }

                string Times = ArrayGpuSmoothed[P].ToString("0.00") + " / " + ArrayCpuSmoothed[P].ToString("0.00");
                TextHelper.DrawText(g, ArrayPassNames[P] + "  " + Times, new Vector2(X + 10, Y + Line * LineHeight), Color.White);
                Line++;
            }

            TextHelper.DrawText(g, "Untimed  " + GetUntimedMilliseconds().ToString("0.00"), new Vector2(X + 10, Y + Line * LineHeight), Color.LightGray);
            Line++;

            if (SpikeCount > 0)
            {
                double SecondsAgo = (CpuClock.Elapsed.TotalMilliseconds - SpikeEnd) / 1000.0;
                string SpikeTitle = "Spike  " + SpikeLength.ToString("0") + " ms   " + SecondsAgo.ToString("0") + " s ago   #" + SpikeCount;
                string SpikeCollectionText = "GC  " + SpikeCollections + "   full GC  " + SpikeFullCollections + "   pause  " + SpikeCollectionPause.ToString("0.0") + " ms";
                TextHelper.DrawText(g, SpikeTitle, new Vector2(X, Y + Line * LineHeight), Color.Orange);
                Line++;
                TextHelper.DrawText(g, SpikeCollectionText, new Vector2(X + 10, Y + Line * LineHeight), Color.Orange);
                Line++;
                double Timed = 0.0;
                for (int P = 0; P < ArrayPassNames.Length; P++)
                {
                    Timed += ArraySpikeCpu[P];
                    if (ArraySpikeCpu[P] < SpikeShownMilliseconds)
                    {
                        continue;
                    }

                    TextHelper.DrawText(g, ArrayPassNames[P] + "  " + ArraySpikeCpu[P].ToString("0.0"), new Vector2(X + 10, Y + Line * LineHeight), Color.White);
                    Line++;
                }

                TextHelper.DrawText(g, "Untimed  " + (SpikeLength - Timed).ToString("0.0"), new Vector2(X + 10, Y + Line * LineHeight), Color.LightGray);
            }

            return Lines * LineHeight + 8;
        }

        // The overlay's text, for RemoteControlServer's /timings. The times only move while the overlay is on.
        public string GetReport()
        {
            System.Text.StringBuilder Report = new System.Text.StringBuilder();
            Report.AppendLine("Recording: " + Enabled + " (F8)");
            Report.AppendLine("GPU " + SmoothedGpuFrame.ToString("0.00") + " ms, CPU " + SmoothedCpuFrame.ToString("0.00") + " ms");
            Report.AppendLine("Pass  GPU / CPU");
            for (int P = 0; P < ArrayPassNames.Length; P++)
            {
                if (Shown(P))
                {
                    Report.AppendLine(ArrayPassNames[P] + "  " + ArrayGpuSmoothed[P].ToString("0.00") + " / " + ArrayCpuSmoothed[P].ToString("0.00"));
                }
            }

            Report.AppendLine("Untimed  " + GetUntimedMilliseconds().ToString("0.00"));

            if (SpikeCount > 0)
            {
                double SecondsAgo = (CpuClock.Elapsed.TotalMilliseconds - SpikeEnd) / 1000.0;
                Report.AppendLine("Spike " + SpikeLength.ToString("0") + " ms, " + SecondsAgo.ToString("0") + " s ago, #" + SpikeCount);
                Report.AppendLine("GC " + SpikeCollections + ", full GC " + SpikeFullCollections + ", pause " + SpikeCollectionPause.ToString("0.0") + " ms");
                double Timed = 0.0;
                for (int P = 0; P < ArrayPassNames.Length; P++)
                {
                    Timed += ArraySpikeCpu[P];
                    if (ArraySpikeCpu[P] >= SpikeShownMilliseconds)
                    {
                        Report.AppendLine(ArrayPassNames[P] + "  " + ArraySpikeCpu[P].ToString("0.0"));
                    }
                }
                Report.AppendLine("Untimed  " + (SpikeLength - Timed).ToString("0.0"));
            }
            return Report.ToString();
        }

        // The frame's CPU time that no pass holds, smoothed like the passes: Present's wait for the GPU and the screen, and whatever runs
        // outside the passes.
        double GetUntimedMilliseconds()
        {
            double Timed = 0.0;
            for (int P = 0; P < ArrayCpuSmoothed.Length; P++)
            {
                Timed += ArrayCpuSmoothed[P];
            }

            return SmoothedCpuFrame - Timed;
        }

        bool Shown(int Pass)
        {
            return ArrayGpuSmoothed[Pass] >= 0.01 || ArrayCpuSmoothed[Pass] >= 0.01;
        }

        public void Dispose()
        {
            Timer.Dispose();
        }
    }
}
