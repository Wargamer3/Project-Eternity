using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One trap circle of a floor (MAP_TRAP_CIRCLE): where it lies, what it does (TrapCircleKind), and its state: waiting for Toan, then
    /// swelling and shrinking away once he has stepped on it (its timer runs from 0 to three halves of pi), then gone.
    /// </summary>
    public class DungeonTrapCircle
    {
        public enum TrapCircleKinds { Stamina, MoneyUp, AbsFull, WhpUp, WhpCure, AllMonsterStamina, MoneyDown, StatDown, WhpDown, WhpQuarter }

        public enum CircleStates { Gone, Waiting, Fading }

        public readonly Vector3 Position;
        public readonly TrapCircleKinds Kind;
        public CircleStates State;
        public float Timer;

        public DungeonTrapCircle(Vector3 Position, TrapCircleKinds Kind)
        {
            this.Position = Position;
            this.Kind = Kind;
            State = CircleStates.Waiting;
            Timer = 0f;
        }
    }
}
