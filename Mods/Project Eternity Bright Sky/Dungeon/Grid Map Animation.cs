using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A frame of a map part's piece that never rests (FUNC_ANIME_DATA, CObjAnime): its place, turn (degrees), size, colour or alpha starts at Start and
    /// changes by Speed each tick, without end or back and forth between Start and End, or takes a value of its own from chance or from the hour.
    /// </summary>
    public class GridMapAnimation
    {
        public enum ValueKinds { None, Position, Rotation, Scale, Color, Alpha }

        private const int ModeLoop = 1;
        private const int ModeStop = 2;
        private const int ModeRepeat = 3;
        private const int ModePingPong = 4;
        private const int ModeRandom = 7;
        private const int ModeClockMinute = 8;
        private const int ModeClockHour = 9;
        private const int ModeTime = 10;
        private const float DayHours = 24f;
        private const float HalfDayHours = 12f;
        private const float FullTurn = 360f;

        /// <summary>
        /// CObjAnime keeps a turn within this many degrees.
        /// </summary>
        private const float TurnLimit = 360000f;

        /// <summary>
        /// The colour that leaves a picture as it is (CFrameAttr's color).
        /// </summary>
        private const float FullColor = 128f;

        /// <summary>
        /// The random values change a picture only, so they are drawn apart from the game's own.
        /// </summary>
        private static readonly Random ValueRandom = new Random();

        /// <summary>
        /// A template's name, or with IsOfTemplate false that of a part placed on the map.
        /// </summary>
        public readonly string PartName;
        public readonly bool IsOfTemplate;
        public readonly string PieceName;
        public readonly string FrameName;
        public readonly ValueKinds ValueKind;
        private readonly int Mode;
        private readonly Vector3 Start;
        private readonly Vector3 Speed;
        private readonly Vector3 End;

        /// <summary>
        /// One number for the three axes.
        /// </summary>
        private readonly bool IsUniform;
        private Vector3 Value;
        private bool IsGoingBack;

        /// <summary>
        /// TemplateName is the template the statement stands in, whatever part it names, or empty for one of the map itself.
        /// </summary>
        public GridMapAnimation(GridMapStatement ActiveStatement, string TemplateName)
        {
            IsOfTemplate = TemplateName != string.Empty;
            PartName = TemplateName;
            if (!IsOfTemplate)
            {
                PartName = ActiveStatement.GetText(0);
            }

            PieceName = ActiveStatement.GetText(1);
            FrameName = ActiveStatement.GetText(2);
            ValueKind = (ValueKinds)ActiveStatement.GetInteger(3);
            Mode = ActiveStatement.GetInteger(4);
            Start = ReadVector(ActiveStatement, 5);
            Speed = ReadVector(ActiveStatement, 8);
            End = ReadVector(ActiveStatement, 11);
            IsUniform = ActiveStatement.GetInteger(14) != 0;
            Value = Start;
            IsGoingBack = false;
        }

        /// <summary>
        /// The animation of a template for one of its parts on a made floor.
        /// </summary>
        public GridMapAnimation(GridMapAnimation Template, string PartName)
            : this(Template, PartName, false)
        {
        }

        /// <summary>
        /// The same animation under another name, still of a template or of a part.
        /// </summary>
        public GridMapAnimation(GridMapAnimation Template, string PartName, bool IsOfTemplate)
        {
            this.PartName = PartName;
            this.IsOfTemplate = IsOfTemplate;
            PieceName = Template.PieceName;
            FrameName = Template.FrameName;
            ValueKind = Template.ValueKind;
            Mode = Template.Mode;
            Start = Template.Start;
            Speed = Template.Speed;
            End = Template.End;
            IsUniform = Template.IsUniform;
            Value = Start;
            IsGoingBack = false;
        }

        /// <summary>
        /// The place, the turn in radians, the size or the colour (1 for the picture's own) the frame has now.
        /// </summary>
        public Vector3 GetValue()
        {
            Vector3 FrameValue = Value;
            if (IsUniform)
            {
                FrameValue = new Vector3(Value.X);
            }

            if (ValueKind == ValueKinds.Rotation)
            {
                return new Vector3(MathHelper.ToRadians(FrameValue.X), MathHelper.ToRadians(FrameValue.Y), MathHelper.ToRadians(FrameValue.Z));
            }

            if (ValueKind == ValueKinds.Color)
            {
                return FrameValue / FullColor;
            }

            return FrameValue;
        }

        /// <summary>
        /// CObjAnime::Step, once a tick, at that hour of the day.
        /// </summary>
        public void Step(float Hour)
        {
            switch (Mode)
            {
                case ModeLoop:
                    Value += Speed;
                    Value = new Vector3(Value.X % TurnLimit, Value.Y % TurnLimit, Value.Z % TurnLimit);
                    break;

                case ModeStop:
                    Value += Speed;
                    if (IsPast(Speed, End))
                    {
                        Value = End;
                    }

                    break;

                case ModeRepeat:
                    Value += Speed;
                    if (IsPast(Speed, End))
                    {
                        Value = Start;
                    }

                    break;

                case ModePingPong:
                    if (IsGoingBack)
                    {
                        Value -= Speed;
                        if (IsPast(-Speed, Start))
                        {
                            Value = Start;
                            IsGoingBack = false;
                        }
                    }
                    else
                    {
                        Value += Speed;
                        if (IsPast(Speed, End))
                        {
                            Value = End;
                            IsGoingBack = true;
                        }
                    }

                    break;

                case ModeRandom:
                    Value = Start + (End - Start) * new Vector3((float)ValueRandom.NextDouble(), (float)ValueRandom.NextDouble(), (float)ValueRandom.NextDouble());
                    break;

                case ModeClockMinute:
                    Value = new Vector3(Value.X, -FullTurn * Hour, Value.Z);
                    break;

                case ModeClockHour:
                    Value = new Vector3(Value.X, -FullTurn * Hour / HalfDayHours, Value.Z);
                    break;

                case ModeTime:
                    Value = Start + (End - Start) * GetTimeRate(Hour);
                    break;
            }
        }

        /// <summary>
        /// 1 from the hour Speed.X to the hour Speed.Y, 0 out of them, and in between during the Speed.Z hours around each.
        /// </summary>
        private float GetTimeRate(float Hour)
        {
            bool IsInTime;
            if (Speed.X < Speed.Y)
            {
                IsInTime = Hour >= Speed.X && Hour < Speed.Y;
            }
            else
            {
                IsInTime = Hour >= Speed.X || Hour < Speed.Y;
            }

            if (IsInTime)
            {
                return 1f;
            }

            if (Speed.Z <= 0f)
            {
                return 0f;
            }

            float NearestHours = Math.Min(GetHoursBetween(Speed.X, Hour), GetHoursBetween(Hour, Speed.Y));
            return Math.Max(0f, 1f - NearestHours / Speed.Z);
        }

        private static float GetHoursBetween(float FirstHour, float SecondHour)
        {
            float Hours = Math.Abs(FirstHour - SecondHour) % DayHours;
            return Math.Min(Hours, DayHours - Hours);
        }

        /// <summary>
        /// CheckOver: the value passed its goal on an axis it moves on.
        /// </summary>
        private bool IsPast(Vector3 Movement, Vector3 Goal)
        {
            return IsPast(Value.X, Movement.X, Goal.X) || IsPast(Value.Y, Movement.Y, Goal.Y) || IsPast(Value.Z, Movement.Z, Goal.Z);
        }

        private static bool IsPast(float AxisValue, float Movement, float Goal)
        {
            return (Movement > 0f && AxisValue >= Goal) || (Movement < 0f && AxisValue <= Goal);
        }

        private static Vector3 ReadVector(GridMapStatement ActiveStatement, int First)
        {
            return new Vector3(ActiveStatement.GetNumber(First), ActiveStatement.GetNumber(First + 1), ActiveStatement.GetNumber(First + 2));
        }
    }
}
