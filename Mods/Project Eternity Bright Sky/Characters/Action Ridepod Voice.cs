using System;
using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CRoboVoiceSystem: while the ridepod is on the floor with its voice unit, it speaks a line now and then (the streamed 8520xxx.wav of
    /// SOUND.DAT, imported as the sound bank RoboVoice). After a wait it picks a line by its life (above 0.8, 0.4 to 0.8, 0.4 and under),
    /// sometimes one for a long ride (one in four after 3600 ticks), one time in two one for the monsters within 340 (four or more, else
    /// fewer), and at 0.2 of its life or under a critical line; then it waits 90 to 389 ticks after the line ends (45 before line 210, which
    /// follows line 200). Stopping it (StopVoice) keeps it quiet for its pause; it starts again by itself.
    /// </summary>
    public class ActionRidepodVoice
    {
        public enum VoiceStates { Off, Wait, Play }

        public const string VoiceBank = "RoboVoice";

        private const int VoiceSampleRate = 48000;
        private const int VoiceBytesPerSample = 2;
        private const int VoiceHeaderBytes = 44;
        private const int TicksPerSecond = 60;
        private const int LongRideTicks = 3600;
        private const float NearMonsterDistance = 340f;
        private const int CrowdedMonsterCount = 4;
        private const int FollowingVoice = 200;
        private const int FollowedVoice = 210;
        private const int FollowWaitTicks = 45;

        private static readonly int[] ArrayHealthyVoice = new int[] { 30, 40, 60, 160 };
        private static readonly int[] ArrayInjuredVoice = new int[] { 80, 90, 190 };
        private static readonly int[] ArrayLowLifeVoice = new int[] { 100, 110, 120, 170, 220 };
        private static readonly int[] ArrayLongRideVoice = new int[] { 70, 140, 150 };
        private static readonly int[] ArrayNearbyVoice = new int[] { 50, 180 };
        private static readonly int[] ArrayCrowdedVoice = new int[] { 130, 200 };
        private static readonly int[] ArrayCriticalVoice = new int[] { 120, 120, 220, 170 };

        private readonly Random VoiceRandom;
        private readonly Dictionary<int, int> DicTicksByVoice;

        public VoiceStates State;
        private int PauseTicks;
        private int PlayTicks;
        private int WaitTicks;
        private int VoiceNumber;
        private int LineTicksLeft;

        public ActionRidepodVoice()
        {
            VoiceRandom = new Random();
            DicTicksByVoice = new Dictionary<int, int>();
            State = VoiceStates.Off;
            PauseTicks = 2;
            PlayTicks = 0;
            WaitTicks = 0;
            VoiceNumber = -1;
            LineTicksLeft = 0;
        }

        /// <summary>
        /// StartVoiceSystem: the first line comes after 60 to 299 ticks.
        /// </summary>
        public void Start()
        {
            State = VoiceStates.Wait;
            VoiceNumber = -1;
            WaitTicks = VoiceRandom.Next(240) + 60;
        }

        /// <summary>
        /// StopVoice: the line playing stops and the voice stays quiet PauseTicks ticks.
        /// </summary>
        public void Stop(ActionSounds Sounds, int Pause)
        {
            if (State == VoiceStates.Play && VoiceNumber >= 0)
            {
                Sounds.Stop(VoiceBank, VoiceNumber);
            }

            State = VoiceStates.Off;
            PauseTicks = Pause;
        }

        /// <summary>
        /// CRoboVoiceSystem::Step, each tick the ridepod is on the floor: LifeRate is its life over its maximum, NearMonsterCount the monsters
        /// within 340 of it.
        /// </summary>
        public void Step(ActionSounds Sounds, float LifeRate, int NearMonsterCount)
        {
            if (State == VoiceStates.Off)
            {
                return;
            }

            if (PauseTicks > 0)
            {
                --PauseTicks;
                return;
            }

            ++PlayTicks;
            if (State == VoiceStates.Wait)
            {
                --WaitTicks;
                if (WaitTicks >= 0)
                {
                    return;
                }

                WaitTicks = 0;
                if (VoiceNumber == -1)
                {
                    VoiceNumber = PickLine(LifeRate, NearMonsterCount);
                }

                Sounds.Play(VoiceBank, VoiceNumber);
                LineTicksLeft = GetLineTicks(VoiceNumber);
                State = VoiceStates.Play;
            }
            else if (State == VoiceStates.Play)
            {
                --LineTicksLeft;
                if (LineTicksLeft > 0)
                {
                    return;
                }

                State = VoiceStates.Wait;
                WaitTicks = VoiceRandom.Next(300) + 90;
                if (VoiceNumber == FollowingVoice)
                {
                    VoiceNumber = FollowedVoice;
                    WaitTicks = FollowWaitTicks;
                }
                else
                {
                    VoiceNumber = -1;
                }
            }
        }

        private int PickLine(float LifeRate, int NearMonsterCount)
        {
            int Line = -1;
            if (LifeRate > 0.8f)
            {
                Line = Pick(ArrayHealthyVoice);
            }

            if (LifeRate <= 0.8f && LifeRate > 0.4f)
            {
                Line = Pick(ArrayInjuredVoice);
            }

            if (LifeRate <= 0.4f)
            {
                Line = Pick(ArrayLowLifeVoice);
            }

            if (VoiceRandom.Next(100) % 4 == 0 && PlayTicks >= LongRideTicks)
            {
                Line = Pick(ArrayLongRideVoice);
            }

            if (VoiceRandom.Next(100) % 2 != 0 && NearMonsterCount > 0)
            {
                if (NearMonsterCount >= CrowdedMonsterCount)
                {
                    Line = Pick(ArrayCrowdedVoice);
                }
                else
                {
                    Line = Pick(ArrayNearbyVoice);
                }
            }

            if (LifeRate <= 0.2f)
            {
                Line = Pick(ArrayCriticalVoice);
            }

            return Line;
        }

        private int Pick(int[] ArrayLine)
        {
            return ArrayLine[VoiceRandom.Next(ArrayLine.Length)];
        }

        /// <summary>
        /// How long a line plays, from its WAV file (mono 16-bit 48 kHz PCM); a second for a line without a file.
        /// </summary>
        private int GetLineTicks(int Line)
        {
            int Ticks;
            if (DicTicksByVoice.TryGetValue(Line, out Ticks))
            {
                return Ticks;
            }

            Ticks = TicksPerSecond;
            string VoicePath = BrightSky2Content.GetSoundPath(VoiceBank, Line);
            if (File.Exists(VoicePath))
            {
                long DataBytes = Math.Max(0L, new FileInfo(VoicePath).Length - VoiceHeaderBytes);
                Ticks = (int)Math.Ceiling(DataBytes * (double)TicksPerSecond / (VoiceSampleRate * VoiceBytesPerSample));
            }

            DicTicksByVoice.Add(Line, Ticks);
            return Ticks;
        }

        /// <summary>
        /// Whether a monster counts for the voice's near lines (ActiveMonster->GetMonsterNum(340)).
        /// </summary>
        public static bool IsNearMonster(float Distance)
        {
            return Distance <= NearMonsterDistance;
        }
    }
}
