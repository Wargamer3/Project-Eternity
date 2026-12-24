using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Spheda of a map (CSphida): where its ball and the distortion it goes into stand, their colours, the shots left, the gauge of the shot and what
    /// the map shows of it. The dungeons' scripts move the ball by themselves (programs 3000 to 3002).
    /// </summary>
    public class StoryEventSpheda
    {
        /// <summary>
        /// The programs of the dungeons' scripts: a shot, the ball brought to the player for one shot, and the same with the last one.
        /// </summary>
        public const int ShotProgram = 3000;
        public const int MoveProgram = 3001;
        public const int LastMoveProgram = 3002;

        /// <summary>
        /// The characters the scripts keep the ball in, red then blue, and the distortion with its light.
        /// </summary>
        public const int BlueBallCharacter = 8;
        public const int RedBallCharacter = 9;
        public const int PinCharacter = 10;
        public const int PinLightCharacter = 11;

        public const int Red = 0;
        public const int Blue = 1;
        public const int ColorCount = 2;
        public const int MaximumShotCount = 99;
        public const int LinePointCount = 5;

        private const int SetUpValley = 1;
        private const int SetUpTour = 2;
        private const float ShotDistance = 800f;

        /// <summary>
        /// The clubs, items 9 to 14: the speed of a full shot, how much the ball turns and how wide the impact zone is.
        /// </summary>
        private const int FirstClub = 9;
        private static readonly float[] ArrayClubPower = { 38f, 40f, 42f, 46f, 44f, 50f };
        private static readonly float[] ArrayClubSpin = { 0.2f, 1.6f, 2.6f, 2.6f, 4f, 1.2f };
        private static readonly int[] ArrayClubSafeLevel = { 6, 4, 5, 3, 2, 1 };

        /// <summary>
        /// The flight the board counts the carry with.
        /// </summary>
        private const int CarryTicks = 600;
        private const float BallHeight = 3f;
        private const float AirDrag = 0.999f;
        private const float Gravity = 0.0045f;

        /// <summary>
        /// How far the map moves in a tick, and how many cells away from the ball.
        /// </summary>
        private const float MapSpeed = 120f;
        private const float MapReach = 10f;

        /// <summary>
        /// _SPHIDA_GET_PG_CURSOR_POS: the gauge's cursor as the scripts count the screen.
        /// </summary>
        private const float CursorX = 360f;
        private const float CursorY = 374.4f;
        private const float CursorStep = 6.5f;

        /// <summary>
        /// The digits of the shots left over the ball.
        /// </summary>
        private const float CounterHeight = 6f;
        private static readonly Vector2 CounterSize = new Vector2(3.6f, 5f);

        /// <summary>
        /// The ribbon behind the ball (_CREATE_SWORD_EFFECT) lasts as many ticks as a weapon's.
        /// </summary>
        private const int TrailHoldTicks = 1000;
        private const float TrailFade = 255f / DungeonWeaponTrail.StepCount;

        private readonly IStoryEventStage Stage;
        private readonly DungeonWeaponTrail Trail;
        private WeaponTrailMesh TrailMesh;
        private bool IsTrailStarted;
        private bool IsPointAdded;

        public readonly StoryEventPowerGauge Gauge;
        public readonly List<Vector3> ListLinePoint;
        public Vector3 PinPosition;
        public Vector3 BallPosition;
        public int PinColor;
        public int BallColor;
        public int ShotCount;

        /// <summary>
        /// The game is on: the player may strike the ball or bring it nearer, unless the last shot is spent on that.
        /// </summary>
        public bool IsPlaying;
        public bool IsLastChallenge;

        /// <summary>
        /// The nine holes of the title's extras when they are what is played, null in the story.
        /// </summary>
        public SphedaTour Tour;

        /// <summary>
        /// What a shot shows: the board, the map and the line the ball would follow on it, and where the map looks.
        /// </summary>
        public bool IsBoardShown;
        public bool IsMapShown;
        public bool IsLineShown;
        public Vector3 MapCenter;
        public ActionMiniMap.MapModes MapMode;
        public Vector2 SpinMark;
        private int ClubNumber;
        private float CarryAngle;

        public StoryEventSpheda(IStoryEventStage Stage)
        {
            this.Stage = Stage;
            Trail = new DungeonWeaponTrail();
            Gauge = new StoryEventPowerGauge();
            ListLinePoint = new List<Vector3>();
            for (int P = 0; P < LinePointCount; ++P)
            {
                ListLinePoint.Add(Vector3.Zero);
            }

            Clear();
        }

        /// <summary>
        /// InitSphida.
        /// </summary>
        public void Clear()
        {
            PinPosition = Vector3.Zero;
            BallPosition = Vector3.Zero;
            PinColor = Red;
            BallColor = Red;
            ShotCount = 0;
            IsPlaying = false;
            IsLastChallenge = false;
            IsBoardShown = false;
            IsMapShown = false;
            IsLineShown = false;
            MapCenter = Vector3.Zero;
            MapMode = ActionMiniMap.MapModes.Small;
            SpinMark = Vector2.Zero;
            ClubNumber = 0;
            CarryAngle = 0f;
            Gauge.Clear();
            ClearTrail();
        }

        public void ClearTrail()
        {
            IsTrailStarted = false;
            IsPointAdded = false;
            Trail.Reset();
        }

        public static bool IsClub(int ItemNumber)
        {
            return ItemNumber >= FirstClub && ItemNumber < FirstClub + ArrayClubPower.Length;
        }

        /// <summary>
        /// Before program 3000: the map looks at the ball, as large as the floor's own when it is shown, and the ball is struck in its middle.
        /// </summary>
        public void PrepareShot(ActionMiniMap.MapModes FloorMapMode)
        {
            MapCenter = BallPosition;
            if (FloorMapMode != ActionMiniMap.MapModes.Off)
            {
                MapMode = FloorMapMode;
            }

            SpinMark = Vector2.Zero;
        }

        /// <summary>
        /// Once a tick after the script: the gauge moves, and the ribbon goes away with the ball that lays it.
        /// </summary>
        public void Step()
        {
            Gauge.Step();
            if (!IsPointAdded)
            {
                ClearTrail();
            }

            IsPointAdded = false;
        }

        /// <summary>
        /// The pad's arrows pull the map, around the ball: to the right and down, 1 each way.
        /// </summary>
        public void PullMap(float WayX, float WayY, float CellWidth)
        {
            float Reach = MapReach * CellWidth;
            MapCenter.X = MathHelper.Clamp(MapCenter.X - WayX * MapSpeed, BallPosition.X - Reach, BallPosition.X + Reach);
            MapCenter.Z = MathHelper.Clamp(MapCenter.Z - WayY * MapSpeed, BallPosition.Z - Reach, BallPosition.Z + Reach);
        }

        /// <summary>
        /// How far the ball falls with the club held, at full power in the direction aimed.
        /// </summary>
        public float GetCarryDistance()
        {
            if (!IsClub(ClubNumber))
            {
                return 0f;
            }

            float Power = ArrayClubPower[ClubNumber - FirstClub];
            float Speed = Power - Power * CarryAngle;
            Vector2 Position = new Vector2(0f, BallHeight);
            Vector2 Velocity = new Vector2((float)(Speed * Math.Cos(CarryAngle)), (float)(Speed * Math.Sin(CarryAngle)));
            for (int T = 0; T < CarryTicks; ++T)
            {
                Velocity.X *= AirDrag;
                Velocity.Y -= Gravity * (T + 1);
                Position += Velocity;
                if (Position.Y <= BallHeight)
                {
                    break;
                }
            }

            return Position.X;
        }

        /// <summary>
        /// The _SPHIDA_ functions of the ball and of the distortion. False for the others.
        /// </summary>
        public bool CallFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            switch (Function)
            {
                case 750: // _SPHIDA_INIT
                    Clear();
                    return true;

                case 751: // _SPHIDA_SET_UP(memory, pictures, map[, hole])
                    Clear();
                    if (ArgumentCount > 2 && Machine.GetInteger(A + 2) == SetUpValley)
                    {
                        SetUpBargaValley();
                    }
                    else if (ArgumentCount > 3 && Machine.GetInteger(A + 2) == SetUpTour)
                    {
                        SetUpHole(SphedaTour.ArrayHole[Machine.GetInteger(A + 3)]);
                    }

                    return true;

                case 752: // _SPHIDA_SET_PLAY_FLAG(on)
                    IsPlaying = Machine.GetInteger(A) != 0;
                    return true;

                case 780: // _SPHIDA_SET_COL_MODEL(memory, model)
                    return true;

                case 757: // _SPHIDA_GET_PIN_POS(&x, &y, &z)
                    SetVector(Machine, A, PinPosition);
                    return true;

                case 758: // _SPHIDA_SET_BALL_POS(x, y, z)
                    BallPosition = new Vector3(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2));
                    return true;

                case 759: // _SPHIDA_GET_BALL_POS(&x, &y, &z)
                    SetVector(Machine, A, BallPosition);
                    return true;

                case 761: // _SPHIDA_GET_PIN_COL(&colour)
                    Machine.SetInteger(A, PinColor);
                    return true;

                case 762: // _SPHIDA_SET_BALL_COL(colour)
                    BallColor = Machine.GetInteger(A);
                    return true;

                case 763: // _SPHIDA_GET_BALL_COL(&colour)
                    Machine.SetInteger(A, BallColor);
                    return true;

                case 764: // _SPHIDA_SET_PAR_COUNT(shots)
                    ShotCount = Machine.GetInteger(A);
                    return true;

                case 765: // _SPHIDA_GET_PAR_COUNT(&shots)
                    Machine.SetInteger(A, ShotCount);
                    return true;

                case 785: // _SPHIDA_SET_NOW_HOLE(hole)
                    Tour.HoleNumber = Machine.GetInteger(A);
                    return true;

                case 786: // _SPHIDA_GET_NOW_HOLE(&hole): only the nine holes have one
                    int HoleNumber = 0;
                    if (Tour != null)
                    {
                        HoleNumber = Tour.HoleNumber;
                    }

                    Machine.SetInteger(A, HoleNumber);
                    return true;

                case 787: // _SPHIDA_SET_SCORE(hole, points)
                    Tour.SetScore(Machine.GetInteger(A), Machine.GetInteger(A + 1));
                    return true;

                case 788: // _SPHIDA_GET_SCORE(hole, &points)
                    Machine.SetInteger(A + 1, Tour.GetScore(Machine.GetInteger(A)));
                    return true;

                case 1015: // _CREATE_SWORD_EFFECT(memory, points, divisions)
                case 1016: // _DELETE_SWORD_EFFECT
                    ClearTrail();
                    return true;

                case 1017: // _SWORD_EFFECT_COLOR: the scripts only give the white of a plain ribbon
                    return true;

                case 1018: // _SWORD_EFFECT_ADD_POINT(edge, other edge)
                    AddTrailPoint(new Vector3(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2)),
                        new Vector3(Machine.GetFloat(A + 3), Machine.GetFloat(A + 4), Machine.GetFloat(A + 5)));
                    return true;

                default:
                    return CallShotFunction(Machine, Function, A);
            }
        }

        /// <summary>
        /// The _SPHIDA_ functions of the player's shot: the map, the gauge, the club and the prizes.
        /// </summary>
        private bool CallShotFunction(MonsterScriptMachine Machine, int Function, int A)
        {
            switch (Function)
            {
                case 753: // _SPHIDA_SET_MINIMAP_FLAG(on)
                    IsMapShown = Machine.GetInteger(A) != 0;
                    return true;

                case 754: // _SPHIDA_SET_MM_LINE_FLAG(on)
                    IsLineShown = Machine.GetInteger(A) != 0;
                    return true;

                case 755: // _SPHIDA_SET_MM_LINE_POS(point, x, y, z)
                    int LinePoint = Machine.GetInteger(A);
                    if (LinePoint < LinePointCount)
                    {
                        ListLinePoint[LinePoint] = new Vector3(Machine.GetFloat(A + 1), Machine.GetFloat(A + 2), Machine.GetFloat(A + 3));
                    }

                    return true;

                case 766: // _SPHIDA_GET_MINI_LEVEL(&size): 0 without a map
                    Machine.SetInteger(A, (int)MapMode);
                    return true;

                case 767: // _SPHIDA_GET_TEXB(&memory): the pictures are known by their names
                    Machine.SetInteger(A, 0);
                    return true;

                case 768: // _SPHIDA_SET_STATUS_FLAG(on)
                    IsBoardShown = Machine.GetInteger(A) != 0;
                    return true;

                case 769: // _SPHIDA_RESET_POWGAGE
                    Gauge.Reset();
                    return true;

                case 770: // _SPHIDA_START_POWGAGE
                    Gauge.Start();
                    return true;

                case 771: // _SPHIDA_TRIGGER_POWGAGE
                    Gauge.Trigger();
                    return true;

                case 772: // _SPHIDA_GET_SHOT_POW(&power)
                    Machine.SetFloat(A, Gauge.Power);
                    return true;

                case 773: // _SPHIDA_GET_POWGAGE_CODE(&code)
                    Machine.SetInteger(A, Gauge.Code);
                    return true;

                case 774: // _SPHIDA_SET_POWGAGE_SAFE_LEVEL(level)
                    Gauge.SetSafeLevel(Machine.GetInteger(A));
                    return true;

                case 775: // _SPHIDA_GET_CULB_DEF(club, &power, &spin, &impact zone)
                    if (IsClub(Machine.GetInteger(A)))
                    {
                        int Club = Machine.GetInteger(A) - FirstClub;
                        Machine.SetFloat(A + 1, ArrayClubPower[Club]);
                        Machine.SetFloat(A + 2, ArrayClubSpin[Club]);
                        Machine.SetInteger(A + 3, ArrayClubSafeLevel[Club]);
                    }

                    return true;

                case 776: // _SPHIDA_SET_SPIN_MARK_POS(x, y)
                    SpinMark = new Vector2(Machine.GetFloat(A), Machine.GetFloat(A + 1));
                    return true;

                case 777: // _SPHIDA_SET_CULB_NO(club)
                    ClubNumber = Machine.GetInteger(A);
                    return true;

                case 778: // _SPHIDA_CALC_CARRY(angle)
                    CarryAngle = Machine.GetFloat(A);
                    return true;

                case 779: // _SPHIDA_GET_PG_CURSOR_POS(&x, &y)
                    Machine.SetFloat(A, CursorX - CursorStep * Gauge.Count);
                    Machine.SetFloat(A + 1, CursorY);
                    return true;

                case 781: // _SPHIDA_GET_PRIZE(number of wins, &item, &count)
                    GridFloorPrize Prize = Stage.GetSphedaPrize(Machine.GetInteger(A));
                    if (Prize != null)
                    {
                        Machine.SetInteger(A + 1, Prize.ItemNumber);
                        Machine.SetInteger(A + 2, Prize.Count);
                    }

                    return true;

                case 782: // _SPHIDA_SET_LAST_CHALLENGE(on)
                    IsLastChallenge = Machine.GetInteger(A) != 0;
                    return true;

                case 783: // _SPHIDA_GET_LAST_CHALLENGE(&on)
                    int LastChallenge = 0;
                    if (IsLastChallenge)
                    {
                        LastChallenge = 1;
                    }

                    Machine.SetInteger(A, LastChallenge);
                    return true;

                case 784: // _SPHIDA_GET_OMAKE_MODE(&on)
                    int TourMode = 0;
                    if (Tour != null)
                    {
                        TourMode = 1;
                    }

                    Machine.SetInteger(A, TourMode);
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Omake_SetUp: one of the nine holes.
        /// </summary>
        private void SetUpHole(SphedaHole NewHole)
        {
            PinPosition = NewHole.PinPosition;
            BallPosition = NewHole.BallPosition;
            PinColor = Tour.GetNextColor();
            BallColor = Tour.GetNextColor();
            ShotCount = NewHole.ShotCount;
            IsPlaying = true;
        }

        /// <summary>
        /// s17_SetUp: the course of Barga's Valley.
        /// </summary>
        private void SetUpBargaValley()
        {
            PinPosition = new Vector3(-1.09f, 201f, -478.03f);
            BallPosition = new Vector3(0f, 65.57f, 1305.04f);
            PinColor = Blue;
            BallColor = Red;
            ShotCount = Math.Min(MaximumShotCount, (int)(Vector3.Distance(PinPosition, BallPosition) / ShotDistance) + 1);
        }

        private void AddTrailPoint(Vector3 Edge, Vector3 OtherEdge)
        {
            IsPointAdded = true;
            if (IsTrailStarted)
            {
                Trail.Step(Edge, OtherEdge);
                return;
            }

            IsTrailStarted = true;
            Trail.Reset();
            Trail.Start(TrailHoldTicks, TrailFade, TrailFade, Edge, OtherEdge);
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection)
        {
            if (!IsTrailStarted)
            {
                return;
            }

            if (TrailMesh == null)
            {
                TrailMesh = new WeaponTrailMesh(g);
            }

            TrailMesh.Draw(g, View, Projection, Trail);
        }

        /// <summary>
        /// DrawParCounter: the shots left over the ball while the player walks.
        /// </summary>
        public void DrawCounter(StoryEventSpriteMesh SpriteMesh, Texture2D Picture)
        {
            string Digits = ShotCount.ToString();
            Vector3 Position = BallPosition + new Vector3(0f, CounterHeight, 0f);
            for (int D = 0; D < Digits.Length; ++D)
            {
                float Offset = (D - (Digits.Length - 1) / 2f) * CounterSize.X;
                SpriteMesh.Draw(Picture, SphedaBoard.GetShotDigit(Digits[D] - '0'), Position, Offset, CounterSize, Color.White);
            }
        }

        private static void SetVector(MonsterScriptMachine Machine, int Index, Vector3 Value)
        {
            Machine.SetFloat(Index, Value.X);
            Machine.SetFloat(Index + 1, Value.Y);
            Machine.SetFloat(Index + 2, Value.Z);
        }
    }
}
