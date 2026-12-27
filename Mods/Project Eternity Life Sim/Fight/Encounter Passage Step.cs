using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The movement of a creature that goes in a straight line through what is on the way: down into the ground, across, then up again, or level with it through walls.
    public sealed class EncounterPassageStep : AutomatedAction
    {
        private const float DiggingUnitsPerSecond = 150f;

        private readonly Vector3 Landing;
        private readonly float DepthUnits;
        // The chunk the mover leaves from, whose frame its start and its landing are in.
        private readonly MapInfo Frame;
        private readonly Vector3 Start;
        private readonly float Length;
        private float Covered;
        private bool IsPassing;

        public EncounterPassageStep(PlayerCharacter Mover, Vector3 Landing, float DepthUnits)
            : base("Passage", Mover)
        {
            this.Landing = Landing;
            this.DepthUnits = DepthUnits;
            Frame = CombatFrame.FrameOf(Mover);
            Start = Mover.Position;
            Length = DepthUnits * 2f + Vector3.Distance(Start, Landing);
        }

        public override void OnStarted()
        {
            IsPassing = true;
            Covered = 0f;
            Owner.Combat.Fall.BeginTraversal(Owner, Start.Z, null);
            Owner.Movement.CurrentPose = Pose.MidAir;
            Vector3 Direction = Landing - Start;
            Owner.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(Direction.X, Direction.Y));
        }

        public override bool Update(GameTime Time)
        {
            float UnitsPerSecond = Owner.Movement.BaseMoveSpeed;
            if (DepthUnits > 0f)
            {
                UnitsPerSecond = DiggingUnitsPerSecond;
            }

            Covered = Math.Min(Length, Covered + UnitsPerSecond * Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
            Place();
            if (Covered < Length)
            {
                return true;
            }

            ComeOut();
            return false;
        }

        private void Place()
        {
            Vector3 Point = CombatFrame.PointForCreature(Owner, GetPoint(), Frame);
            if (Owner.Movement.PhysicsDriven)
            {
                Owner.Movement.Physics.MoveTraversalBody(Owner, Point);
                Owner.Combat.Fall.NotePosition(Owner, Owner.Position.Z);
            }
            else
            {
                Owner.Movement.PlaceAt(Point);
            }
        }

        private Vector3 GetPoint()
        {
            float Across = Vector3.Distance(Start, Landing);
            if (Covered < DepthUnits)
            {
                return Start - Vector3.UnitZ * Covered;
            }

            if (Covered < DepthUnits + Across)
            {
                return Vector3.Lerp(Start, Landing, (Covered - DepthUnits) / Across) - Vector3.UnitZ * DepthUnits;
            }

            return Landing - Vector3.UnitZ * Math.Max(0f, Length - Covered);
        }

        private void ComeOut()
        {
            IsPassing = false;
            Owner.Combat.Fall.Reset(Owner, Owner.Position.Z);
            if (Owner.CurrentHP > 0)
            {
                Owner.Movement.CurrentPose = Pose.Stand;
            }
        }

        // Nothing leaves it in the ground or in a wall: a move cut short, as by the end of the fight, still ends where it was going.
        public override void OnCancel()
        {
            if (!IsPassing)
            {
                return;
            }

            Covered = Length;
            Place();
            ComeOut();
        }

        protected override AutomatedAction Copy()
        {
            return new EncounterPassageStep(Owner, Landing, DepthUnits);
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
