using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A frame of a map part's piece that never rests (FUNC_ANIME_DATA, CObjAnime): its place, turn (degrees) or size starts at Start and changes
    /// by Speed each tick, without end or back and forth between Start and End.
    /// </summary>
    public class GridMapAnimation
    {
        public enum ValueKinds { None, Position, Rotation, Scale }

        private const int ModeLoop = 1;
        private const int ModeStop = 2;
        private const int ModeRepeat = 3;
        private const int ModePingPong = 4;

        /// <summary>
        /// CObjAnime keeps a turn within this many degrees.
        /// </summary>
        private const float TurnLimit = 360000f;

        public readonly string PartName;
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

        public GridMapAnimation(GridMapStatement ActiveStatement)
        {
            PartName = ActiveStatement.GetText(0);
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
        {
            this.PartName = PartName;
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
        /// The place, the turn in radians or the size the frame has now.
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

            return FrameValue;
        }

        /// <summary>
        /// CObjAnime::Step, once a tick.
        /// </summary>
        public void Step()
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
            }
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
