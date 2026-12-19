using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Watches round after round, each round of Seconds relieving FunRelief, until the viewer's fun is full, so one show answers the need.
    public class WatchShowAction : LifeSimStep
    {
        readonly bool Sitting;
        readonly double Seconds;
        readonly int FunRelief;
        double RoundRemaining;

        public override Pose PoseNeeded
        {
            get
            {
                if (Sitting)
                {
                    return Pose.Sit;
                }
                else
                {
                    return Pose.Stand;
                }
            }
        }

        public override Pose PoseLeft
        {
            get
            {
                if (Sitting)
                {
                    return Pose.Sit;
                }
                else
                {
                    return Pose.Stand;
                }
            }
        }

        public WatchShowAction(PlayerCharacter Owner, bool Sitting)
            : this(Owner, Sitting, 0.4, 20)
        {
        }

        public WatchShowAction(PlayerCharacter Owner, bool Sitting, double Seconds, int FunRelief)
            : base("Watch", Owner, Seconds)
        {
            this.Sitting = Sitting;
            this.Seconds = Seconds;
            this.FunRelief = FunRelief;
            RoundRemaining = Seconds;
        }

        protected override bool CanUseFurniture(FurnitureItem Furniture)
        {
            bool OpenCondition = Furniture.Open;

            if (OpenCondition)
            {
                Microsoft.Xna.Framework.Vector3 SelectedVector3BeforeSelection = ChunkOrigin.ChunkToPiece(Owner, Furniture, Owner.Position);
                Pose CurrentPoseBeforeSelection = Owner.Movement.CurrentPose;
                LifeSimCharacterParams SharedMapContex2 = Owner.SharedMapContex;
                MapInfo CurrentMapInfo2 = null;
                if (SharedMapContex2 != null)
                {
                    CurrentMapInfo2 = SharedMapContex2.CurrentMapInfo;
                }
            
                OpenCondition = FurnitureUse.CanWatchFrom(Furniture, SelectedVector3BeforeSelection, CurrentPoseBeforeSelection, FurnitureUse.Spacing(CurrentMapInfo2));
            }

            return OpenCondition;
        }

        protected override bool AdvanceUse(GameTime Time)
        {
            RoundRemaining -= Time.ElapsedGameTime.TotalSeconds;
            while (RoundRemaining <= 0d && Owner.Fun > 0)
            {
                Owner.Fun = System.Math.Max(0, Owner.Fun - FunRelief);
                RoundRemaining += Seconds;
            }

            return Owner.Fun > 0;
        }

        protected override AutomatedAction Copy()
        {
            return new WatchShowAction(Owner, Sitting, Seconds, FunRelief);
        }
    }
}
