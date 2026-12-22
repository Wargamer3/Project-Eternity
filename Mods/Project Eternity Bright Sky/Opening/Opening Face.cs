using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An opening character's face (FaceChange and its copies in game/title/op_b.cpp, op_c.cpp and rushmovi.cpp): the eyes and the mouth its
    /// object asks for, taken from a strip of frames counted from its bottom and pasted on the face's picture.
    /// </summary>
    public class OpeningFace
    {
        /// <summary>
        /// Movie: the eyes are in three columns of ten, eight and the rest, and the mouths in a fourth (FaceChangeMovie).
        /// </summary>
        public enum Layouts { Strip, Movie }

        /// <summary>
        /// The characters whose raised brow or open mouth goes on by itself to the next picture.
        /// </summary>
        public enum Habits { None, Elder, General }

        private const int FrameWidth = 128;
        private const int PlateSize = 128;
        private const int MovieFirstColumnEyes = 10;
        private const int MovieSecondColumnEyes = 18;
        private const int MovieMouthColumn = 384;
        private const int BlinkChance = 200;
        private const float BlinkTime = 15f;
        private const int MouthCount = 4;
        private const float MouthClock = 100f;
        private const int MouthPeriod = 6;

        public readonly OpeningPlate Plate;
        private readonly Layouts Layout;
        private readonly Habits Habit;
        private readonly int EyeBottom;
        private readonly int EyeHeight;
        private readonly int MouthBottom;
        private readonly int MouthHeight;
        private readonly int StripBottom;
        private readonly int LastEye;
        private readonly bool IsBlinking;
        private int ShownEye;
        private int ShownMouth;

        public OpeningFace(OpeningPlate Plate, Layouts Layout, Habits Habit, int EyeBottom, int EyeHeight, int MouthBottom, int MouthHeight, int StripBottom,
            int LastEye, bool IsBlinking)
        {
            this.Plate = Plate;
            this.Layout = Layout;
            this.Habit = Habit;
            this.EyeBottom = EyeBottom;
            this.EyeHeight = EyeHeight;
            this.MouthBottom = MouthBottom;
            this.MouthHeight = MouthHeight;
            this.StripBottom = StripBottom;
            this.LastEye = LastEye;
            this.IsBlinking = IsBlinking;
            ShownEye = -1;
            ShownMouth = -1;
        }

        /// <summary>
        /// One tick, FrameStep being the camera's step, the script's clock.
        /// </summary>
        public void Step(GraphicsDevice g, OpeningObject Owner, float FrameStep, Random Randomizer)
        {
            if (IsBlinking)
            {
                StepEyes(Owner, FrameStep, Randomizer);
            }

            int Eye = Owner.Eye;
            StepEyeHabit(Owner);
            if (Layout == Layouts.Strip)
            {
                StepMouth(Owner, FrameStep, Randomizer);
            }

            int Mouth = Owner.Mouth;
            if (Habit == Habits.Elder && Owner.Mouth == 4)
            {
                Owner.Mouth = 5;
            }

            if (Eye == ShownEye && Mouth == ShownMouth)
            {
                return;
            }

            ShownEye = Eye;
            ShownMouth = Mouth;
            Plate.Begin();
            Plate.Paste(GetEyeSource(Eye), 0, PlateSize - EyeHeight - EyeBottom);
            Plate.Paste(GetMouthSource(Mouth), 0, PlateSize - MouthHeight - MouthBottom);
            Plate.End(g);
        }

        private Rectangle GetEyeSource(int Eye)
        {
            int Column = 0;
            if (Layout == Layouts.Movie && Eye >= MovieSecondColumnEyes)
            {
                Column = FrameWidth * 2;
                Eye -= MovieSecondColumnEyes;
            }
            else if (Layout == Layouts.Movie && Eye >= MovieFirstColumnEyes)
            {
                Column = FrameWidth;
                Eye -= MovieFirstColumnEyes;
            }

            return new Rectangle(Column, StripBottom - EyeHeight * (Eye + 1), FrameWidth, EyeHeight);
        }

        private Rectangle GetMouthSource(int Mouth)
        {
            int Column = FrameWidth;
            if (Layout == Layouts.Movie)
            {
                Column = MovieMouthColumn;
            }

            return new Rectangle(Column, StripBottom - MouthHeight * (Mouth + 1), FrameWidth, MouthHeight);
        }

        /// <summary>
        /// The eyes the script set hold for their time; then they blink about once in 200 ticks.
        /// </summary>
        private void StepEyes(OpeningObject Owner, float FrameStep, Random Randomizer)
        {
            if (Owner.Eye > LastEye)
            {
                Owner.EyeState = OpeningObject.EyeStates.Idle;
            }

            if (Owner.EyeTime >= FrameStep)
            {
                Owner.EyeTime -= FrameStep;
                if (Owner.EyeState == OpeningObject.EyeStates.Closing && Owner.Eye < LastEye)
                {
                    ++Owner.Eye;
                    if (Owner.Eye == LastEye)
                    {
                        Owner.EyeState = OpeningObject.EyeStates.Opening;
                    }
                }
                else if (Owner.EyeState == OpeningObject.EyeStates.Opening && Owner.Eye > 0)
                {
                    --Owner.Eye;
                }

                return;
            }

            if (Randomizer.Next(BlinkChance) == 0)
            {
                if (Owner.Eye == 0)
                {
                    Owner.EyeState = OpeningObject.EyeStates.Closing;
                    Owner.Eye = 1;
                    Owner.EyeTime = BlinkTime * FrameStep;
                }

                return;
            }

            if (Habit == Habits.Elder && Owner.Eye == 5)
            {
                Owner.Eye = 4;
                Owner.EyeTime = FrameStep;
                return;
            }

            Owner.Eye = 0;
            Owner.EyeState = OpeningObject.EyeStates.Idle;
        }

        /// <summary>
        /// An eye number the script set is stepped on by one while its time lasts.
        /// </summary>
        private void StepEyeHabit(OpeningObject Owner)
        {
            if (Owner.EyeTime <= 1f)
            {
                return;
            }

            if (Habit == Habits.Elder && (Owner.Eye == 4 || Owner.Eye == 6))
            {
                ++Owner.Eye;
            }
            else if (Habit == Habits.General && Owner.Eye == 3)
            {
                Owner.Eye = 4;
            }
        }

        /// <summary>
        /// While the line lasts a talking mouth takes a new shape each time its clock's hundredths are a multiple of six; then it closes.
        /// </summary>
        private static void StepMouth(OpeningObject Owner, float FrameStep, Random Randomizer)
        {
            if (Owner.MouthTime >= FrameStep)
            {
                Owner.MouthTime -= FrameStep;
                if (Owner.IsTalking && (int)(MouthClock * Owner.MouthTime) % MouthPeriod == 0)
                {
                    Owner.Mouth = Randomizer.Next(MouthCount);
                }

                return;
            }

            Owner.Mouth = 0;
            Owner.IsTalking = false;
        }
    }
}
