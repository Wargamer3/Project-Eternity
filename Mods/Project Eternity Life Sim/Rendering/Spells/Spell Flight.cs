using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What goes from the hands of a spell user to one target: it follows it as it moves, waits there for the rules to say what it does, and goes on past a target it misses.
    public sealed class SpellFlight
    {
        private const float PastSeconds = .3f;
        private const float LightMeters = 6f;
        private const float LightStrength = 1.1f;

        // Null for a spell sent to a place.
        public readonly PlayerCharacter Target;
        private readonly SpellLook Look;
        private readonly Vector3 Start;
        private readonly float FlightSeconds;
        private readonly WorldBurst Shown;
        private Vector3 End;
        private float ElapsedSeconds;
        private float SecondsPast;
        private bool IsMissed;
        private bool _HasEnded;

        public bool HasEnded { get { return _HasEnded; } }

        // Place: where a spell without a target goes, in absolute space.
        public SpellFlight(string AnimationName, SpellLook Look, Vector3 Start, PlayerCharacter Target, Vector3 Place, float FlightSeconds)
        {
            this.Look = Look;
            this.Start = Start;
            this.Target = Target;
            this.FlightSeconds = FlightSeconds;
            End = Place;
            Shown = new WorldBurst(AnimationName, Start, Matrix.Identity);
            Shown.Light = Look.CreateLight(LightMeters * PracticeMath.UnitsPerMeter, LightStrength, Vector3.Zero, 0f);
            Move();
            WorldBursts.Add(Shown);
        }

        public void Advance(float Seconds)
        {
            ElapsedSeconds += Seconds;
            if (IsMissed && ElapsedSeconds >= FlightSeconds)
            {
                SecondsPast += Seconds;
                _HasEnded = SecondsPast >= PastSeconds;
            }

            if (_HasEnded)
            {
                WorldBursts.Remove(Shown);
                return;
            }

            Move();
        }

        // It is over: what happens there takes its place.
        public void Land()
        {
            _HasEnded = true;
            WorldBursts.Remove(Shown);
        }

        public void Miss()
        {
            IsMissed = true;
        }

        private void Move()
        {
            if (Target != null && !IsMissed)
            {
                End = Target.Animation.GetAbsoluteBonePosition("Spine2");
            }

            Vector3 Way = End - Start;
            float Length = Way.Length();
            if (Length < 1f)
            {
                return;
            }

            float Share = 1f;
            if (FlightSeconds > 0f)
            {
                Share = MathHelper.Min(1f, ElapsedSeconds / FlightSeconds) + SecondsPast / FlightSeconds;
            }

            float Rise = Length * Look.ArcRise * 4f;
            Vector3 Heading = Vector3.Normalize(Way + Vector3.Up * (Rise * (1f - 2f * Share)));
            Shown.MoveTo(Start + Way * Share + Vector3.Up * (Rise * Share * (1f - Share)), GetTurn(Heading));
        }

        // The +Y of the effect goes along its way.
        public static Matrix GetTurn(Vector3 Heading)
        {
            Vector3 Side = Vector3.Cross(Heading, Vector3.Up);
            if (Side.LengthSquared() < .0001f)
            {
                Side = Vector3.Right;
            }

            Side.Normalize();
            Matrix Turn = Matrix.Identity;
            Turn.Right = Side;
            Turn.Up = Heading;
            Turn.Backward = Vector3.Cross(Side, Heading);
            return Turn;
        }
    }
}
