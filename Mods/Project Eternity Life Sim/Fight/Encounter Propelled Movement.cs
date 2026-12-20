using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The step after a Stride or a Leap that a spell propels, as a wind at the mover's back: once the move ends, the mover is carried on in the direction
    // of its last 5 feet, as a forced movement that provokes no reaction. A reaction that stops the move stops the propulsion too.
    public sealed class EncounterPropelledMovement : AutomatedAction
    {
        private const float LastStretchFeet = 5f;

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter SpellUser;
        private readonly int DistanceFeet;
        // The path of a Stride, whose last 5 feet give the direction. Null for a Leap, whose direction runs from where it started.
        private readonly FollowPath StridePath;
        private readonly Vector3 StartPosition;

        public EncounterPropelledMovement(OverworldEncounter Encounter, PlayerCharacter Mover, PlayerCharacter SpellUser, int DistanceFeet, FollowPath StridePath)
            : base("Propelled", Mover)
        {
            this.Encounter = Encounter;
            this.SpellUser = SpellUser;
            this.DistanceFeet = DistanceFeet;
            this.StridePath = StridePath;
            StartPosition = Mover.Position;
        }

        public override void OnStarted()
        {
        }

        public override bool Update(GameTime gameTime)
        {
            Encounter.StopWatchingMovement(Owner);
            if (Owner.CurrentHP > 0)
            {
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Owner).AddText(" is carried ").AddNumber(DistanceFeet).AddText(" feet farther."));
                Encounter.ForceCombatantMovement(SpellUser, Owner, GetDirection(), DistanceFeet / 5, false, null);
            }

            return false;
        }

        // The direction of the move's last 5 feet: along the end of a Stride's path, or from where a Leap started to where it landed.
        private Vector3 GetDirection()
        {
            if (StridePath == null || StridePath.Segments.Count == 0)
            {
                return Owner.Position - StartPosition;
            }

            PathSegment LastSegment = StridePath.Segments[StridePath.Segments.Count - 1];
            Vector3 End = LastSegment.Polyline[LastSegment.Polyline.Count - 1];
            Vector3 Back = End;
            float Remaining = PracticeMath.ToUnits(LastStretchFeet);
            for (int P = LastSegment.Polyline.Count - 2; P >= 0 && Remaining > 0f; P--)
            {
                Vector3 Point = LastSegment.Polyline[P];
                float Length = Vector3.Distance(Back, Point);
                if (Length >= Remaining)
                {
                    Back += Vector3.Normalize(Point - Back) * Remaining;
                    Remaining = 0f;
                }
                else
                {
                    Back = Point;
                    Remaining -= Length;
                }
            }

            return End - Back;
        }

        // A reaction that stops the move ends it there.
        public override void OnCancel()
        {
        }

        protected override AutomatedAction Copy()
        {
            return new EncounterPropelledMovement(Encounter, Owner, SpellUser, DistanceFeet, StridePath);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }
    }
}
