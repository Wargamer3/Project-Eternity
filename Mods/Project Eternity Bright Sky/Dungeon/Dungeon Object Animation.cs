using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An object animation of the event script (OBJ_ANIME_SEQ, _OBJ_ANIME): a value of a handle's object, its turn, place, scale or colour,
    /// that the scene sets each tick (ObjAnimePlay) and then steps the way its mode says: on and on, back to the start past the end, back and
    /// forth between the two ends, to the end and no further, or at random between the two ends. Turns are in radians and kept between -pi
    /// and pi.
    /// </summary>
    public class DungeonObjectAnimation
    {
        public enum Properties { None = -1, Rotation = 0, Position = 1, Scale = 2, Color = 3 }

        public enum Modes { Linear = 0, Wrap = 1, PingPong = 2, Once = 3, Random = 4, RandomWalk = 5, RandomUniform = 6, RandomWalkUniform = 7 }

        public Properties Property;
        public Modes Mode;

        /// <summary>
        /// The handle whose object the animation sets.
        /// </summary>
        public int Handle;
        public Vector3 Step;
        public Vector3 From;
        public Vector3 To;

        /// <summary>
        /// The value the next tick sets, from From.
        /// </summary>
        public Vector3 Current;

        public DungeonObjectAnimation()
        {
            Clear();
        }

        public bool IsActive
        {
            get
            {
                return Property != Properties.None;
            }
        }

        /// <summary>
        /// ClearObjAnime: the animation stops, its object keeps the last value it set.
        /// </summary>
        public void Clear()
        {
            Property = Properties.None;
            Mode = Modes.Linear;
            Handle = 0;
            Step = Vector3.Zero;
            From = Vector3.Zero;
            To = Vector3.Zero;
            Current = Vector3.Zero;
        }

        /// <summary>
        /// init_obj_anime: the animation starts on the handle's object from NewFrom.
        /// </summary>
        public void Start(int NewHandle, Properties NewProperty, Modes NewMode, Vector3 NewStep, Vector3 NewFrom, Vector3 NewTo)
        {
            Handle = NewHandle;
            Property = NewProperty;
            Mode = NewMode;
            Step = NewStep;
            From = NewFrom;
            To = NewTo;
            Current = NewFrom;
        }

        /// <summary>
        /// InitObjAnime on a map part's record: the property and the mode in its position, then either the ticks from one end to the other, with
        /// the value it starts at in its parameters, or no ticks and the step there; its two ends in its rotation and its values. Turns are in
        /// degrees in the record.
        /// </summary>
        public void Start(DungeonSceneFunction Function)
        {
            Vector3 Parameter = new Vector3(Function.Parameters.X, Function.Parameters.Y, Function.Parameters.Z);
            Vector3 End = new Vector3(Function.Values.X, Function.Values.Y, Function.Values.Z);
            Vector3 Start = Function.Rotation;
            Properties NewProperty = (Properties)(int)Function.Position.X;
            if (NewProperty == Properties.Rotation)
            {
                float Degree = MathHelper.Pi / 180f;
                Parameter *= Degree;
                End *= Degree;
                Start *= Degree;
            }

            int Ticks = (int)Function.Position.Z;
            Vector3 NewStep = Parameter;
            if (Ticks > 0)
            {
                NewStep = (End - Start) / Ticks;
            }

            this.Start(0, NewProperty, (Modes)(int)Function.Position.Y, NewStep, Start, End);
            if (Ticks > 0)
            {
                Current = Parameter;
            }
        }

        /// <summary>
        /// ObjAnimePlay after the value was set: the next value. The random modes draw from AnimationRandom.
        /// </summary>
        public void Advance(Random AnimationRandom)
        {
            switch (Mode)
            {
                case Modes.Linear:
                    Current += Step;
                    break;

                case Modes.Wrap:
                    Current += Step;
                    Current = new Vector3(Wrap(Current.X, From.X, To.X, Step.X), Wrap(Current.Y, From.Y, To.Y, Step.Y), Wrap(Current.Z, From.Z, To.Z, Step.Z));
                    break;

                case Modes.PingPong:
                    Current += Step;
                    float[] ArrayCurrent = { Current.X, Current.Y, Current.Z };
                    float[] ArrayStep = { Step.X, Step.Y, Step.Z };
                    float[] ArrayFrom = { From.X, From.Y, From.Z };
                    float[] ArrayTo = { To.X, To.Y, To.Z };
                    for (int A = 0; A < 3; ++A)
                    {
                        if (IsPastEnd(ArrayCurrent[A], ArrayTo[A], ArrayStep[A]))
                        {
                            ArrayStep[A] = -ArrayStep[A];
                            ArrayCurrent[A] = ArrayTo[A];
                            ArrayTo[A] = ArrayFrom[A];
                            ArrayFrom[A] = ArrayCurrent[A];
                        }
                    }

                    Current = new Vector3(ArrayCurrent[0], ArrayCurrent[1], ArrayCurrent[2]);
                    Step = new Vector3(ArrayStep[0], ArrayStep[1], ArrayStep[2]);
                    From = new Vector3(ArrayFrom[0], ArrayFrom[1], ArrayFrom[2]);
                    To = new Vector3(ArrayTo[0], ArrayTo[1], ArrayTo[2]);
                    break;

                case Modes.Once:
                    Current += Step;
                    if (IsPastEnd(Current.X, To.X, Step.X))
                    {
                        Current.X = To.X;
                        Step.X = 0f;
                    }

                    if (IsPastEnd(Current.Y, To.Y, Step.Y))
                    {
                        Current.Y = To.Y;
                        Step.Y = 0f;
                    }

                    if (IsPastEnd(Current.Z, To.Z, Step.Z))
                    {
                        Current.Z = To.Z;
                        Step.Z = 0f;
                    }
                    break;

                case Modes.Random:
                    Current = From + (To - From) * new Vector3((float)AnimationRandom.NextDouble(), (float)AnimationRandom.NextDouble(),
                        (float)AnimationRandom.NextDouble());
                    break;

                case Modes.RandomUniform:
                    float UniformValue = From.X + (To.X - From.X) * (float)AnimationRandom.NextDouble();
                    Current = new Vector3(UniformValue, UniformValue, UniformValue);
                    break;

                case Modes.RandomWalk:
                    Current += Step * new Vector3((float)AnimationRandom.NextDouble() - 0.5f, (float)AnimationRandom.NextDouble() - 0.5f,
                        (float)AnimationRandom.NextDouble() - 0.5f);
                    Current = Vector3.Clamp(Current, From, To);
                    break;

                case Modes.RandomWalkUniform:
                    float WalkValue = MathHelper.Clamp(Current.X + Step.X * ((float)AnimationRandom.NextDouble() - 0.5f), From.X, To.X);
                    Current = new Vector3(WalkValue, WalkValue, WalkValue);
                    break;
            }

            if (Property == Properties.Rotation)
            {
                Current = new Vector3(MathHelper.WrapAngle(Current.X), MathHelper.WrapAngle(Current.Y), MathHelper.WrapAngle(Current.Z));
            }
        }

        /// <summary>
        /// end_check: whether the value went past the end in the step's direction.
        /// </summary>
        public static bool IsPastEnd(float Value, float End, float StepValue)
        {
            if (StepValue > 0f)
            {
                return Value > End;
            }

            return Value < End;
        }

        private static float Wrap(float Value, float Start, float End, float StepValue)
        {
            if (IsPastEnd(Value, End, StepValue))
            {
                return Start;
            }

            return Value;
        }
    }
}
