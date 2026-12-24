using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The movement of a creature a wind carries, with those carried along (CarryPlan). It is the mover's step: the others move with it.
    public sealed class EncounterCarryStep : AutomatedAction
    {
        private const float UnitsPerSecond = 500f;
        private const float ShortestSeconds = .6f;

        private readonly CarryPlan Plan;
        private float Duration;
        private float Elapsed;
        private bool IsCarrying;

        public EncounterCarryStep(PlayerCharacter Mover, CarryPlan Plan)
            : base("Carry", Mover)
        {
            this.Plan = Plan;
        }

        public override void OnStarted()
        {
            IsCarrying = true;
            Elapsed = 0f;
            Duration = Math.Max(ShortestSeconds, Plan.ListCarriedCreature[0].GetLength() / UnitsPerSecond);
            foreach (CarriedCreature LeavingCreature in Plan.ListCarriedCreature)
            {
                LeavingCreature.Leave();
            }
        }

        public override bool Update(GameTime Time)
        {
            Elapsed = Math.Min(Duration, Elapsed + Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
            foreach (CarriedCreature MovedCreature in Plan.ListCarriedCreature)
            {
                MovedCreature.MoveTo(Elapsed / Duration);
            }

            if (Elapsed < Duration)
            {
                return true;
            }

            SetDown();
            return false;
        }

        private void SetDown()
        {
            IsCarrying = false;
            foreach (CarriedCreature LandingCreature in Plan.ListCarriedCreature)
            {
                LandingCreature.Land();
            }
        }

        // Nothing leaves them in the air: a move cut short, as by the end of the fight, still sets them down where they were going.
        public override void OnCancel()
        {
            if (!IsCarrying)
            {
                return;
            }

            foreach (CarriedCreature MovedCreature in Plan.ListCarriedCreature)
            {
                MovedCreature.MoveTo(1f);
            }

            SetDown();
        }

        protected override AutomatedAction Copy()
        {
            return new EncounterCarryStep(Owner, Plan);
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
