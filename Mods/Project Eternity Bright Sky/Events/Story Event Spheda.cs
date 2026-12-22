using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Spheda of a map (CSphida): where its ball and the distortion it goes into stand and their colours. The scripts move the ball by themselves.
    /// The player's own shot, its gauge and its clubs are not here.
    /// </summary>
    public class StoryEventSpheda
    {
        private const int SetUpValley = 1;
        private const int Blue = 0;
        private const int Red = 1;
        private const float ShotDistance = 800f;
        private const int MaximumShotCount = 99;

        /// <summary>
        /// The ribbon behind the ball (_CREATE_SWORD_EFFECT) lasts as many ticks as a weapon's.
        /// </summary>
        private const int TrailHoldTicks = 1000;
        private const float TrailFade = 255f / DungeonWeaponTrail.StepCount;

        private readonly DungeonWeaponTrail Trail;
        private WeaponTrailMesh TrailMesh;
        private bool IsTrailStarted;
        private bool IsPointAdded;
        private Vector3 PinPosition;
        private Vector3 BallPosition;
        private int PinColor;
        private int BallColor;
        private int ShotCount;

        public StoryEventSpheda()
        {
            Trail = new DungeonWeaponTrail();
            Clear();
        }

        /// <summary>
        /// InitSphida.
        /// </summary>
        public void Clear()
        {
            PinPosition = Vector3.Zero;
            BallPosition = Vector3.Zero;
            PinColor = Blue;
            BallColor = Blue;
            ShotCount = 0;
            ClearTrail();
        }

        public void ClearTrail()
        {
            IsTrailStarted = false;
            IsPointAdded = false;
            Trail.Reset();
        }

        /// <summary>
        /// Once a tick after the script: the ribbon goes away with the ball that lays it.
        /// </summary>
        public void Step()
        {
            if (!IsPointAdded)
            {
                ClearTrail();
            }

            IsPointAdded = false;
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

                case 751: // _SPHIDA_SET_UP(memory, pictures, map)
                    Clear();
                    if (ArgumentCount > 2 && Machine.GetInteger(A + 2) == SetUpValley)
                    {
                        SetUpBargaValley();
                    }

                    return true;

                case 752: // _SPHIDA_SET_PLAY_FLAG(on)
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
                    return false;
            }
        }

        /// <summary>
        /// s17_SetUp: the course of Barga's Valley.
        /// </summary>
        private void SetUpBargaValley()
        {
            PinPosition = new Vector3(-1.09f, 201f, -478.03f);
            BallPosition = new Vector3(0f, 65.57f, 1305.04f);
            PinColor = Red;
            BallColor = Blue;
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

        private static void SetVector(MonsterScriptMachine Machine, int Index, Vector3 Value)
        {
            Machine.SetFloat(Index, Value.X);
            Machine.SetFloat(Index + 1, Value.Y);
            Machine.SetFloat(Index + 2, Value.Z);
        }
    }
}
