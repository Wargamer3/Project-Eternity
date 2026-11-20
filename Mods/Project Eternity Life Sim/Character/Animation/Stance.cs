using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class StanceSequence
    {
        public static List<AutomatedAction> Splice(Pose Current, List<AutomatedAction> Steps)
        {
            List<AutomatedAction> ListPrepared = new List<AutomatedAction>();
            if (Steps == null)
            {
                return ListPrepared;
            }

            Pose PoseNow = Current;
            for (int S = 0; S < Steps.Count; S++)
            {
                AutomatedAction Step = Steps[S];
                if (Step.HitStaysInPose)
                {
                    ListPrepared.Add(Step);
                    continue;
                }

                if (PoseNow == Pose.Sit && Step.PoseNeeded == Pose.Stand)
                {
                    ListPrepared.Add(new StandUpAction(Step.Owner));
                    PoseNow = Pose.Stand;
                }
                else if (PoseNow == Pose.Stand && Step.PoseNeeded == Pose.Sit)
                {
                    ListPrepared.Add(new SitDownAction(Step.Owner, Step.GetSeatTarget()));
                    PoseNow = Pose.Sit;
                }

                ListPrepared.Add(Step);
                PoseNow = Step.PoseLeft;
            }

            return ListPrepared;
        }
    }

    public class StandUpAction : AutomatedAction
    {

        public override Pose PoseNeeded => Pose.Sit;

        public override Pose PoseLeft => Pose.Stand;

        public StandUpAction(PlayerCharacter Owner)
            : base("Stand Up", Owner)
        {
        }

        public override void OnStarted()
        {
            Owner.Movement.Seating.BeginStand(Owner);
        }

        public override bool Update(GameTime gameTime)
        {
            return Owner.Movement.Seating.Advance(Owner, System.Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
        }

        public override void OnCancel()
        {
            Owner.Movement.Seating.Cancel(Owner);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override AutomatedAction Copy()
        {
            return new StandUpAction(Owner);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }
    }

    public class SitDownAction : AutomatedAction
    {
        private readonly SeatMotion.Target Destination;

        public override Pose PoseNeeded => Pose.Stand;

        public override Pose PoseLeft => Pose.Sit;

        public SitDownAction(PlayerCharacter Owner)
            : this(Owner, null)
        {
        }

        internal SitDownAction(PlayerCharacter Owner, SeatMotion.Target Destination)
            : base("Sit Down", Owner)
        {
            this.Destination = Destination;
        }

        public override void OnStarted()
        {
            Owner.Movement.Seating.BeginSit(Owner, Destination);
        }

        public override bool Update(GameTime gameTime)
        {
            return Owner.Movement.Seating.Advance(Owner, System.Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
        }

        public override void OnCancel()
        {
            Owner.Movement.Seating.Cancel(Owner);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override AutomatedAction Copy()
        {
            return new SitDownAction(Owner, Destination);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }
    }
}
