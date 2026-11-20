using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class WatchShowInteraction : LifeInteraction
    {
        public override string Name => "WatchShowAction";

        public override void Offer(InteractionContext Context, List<InteractionChoice> Choices)
        {
            FurnitureItem Box;
            if (Context == null)
            {
                Box = null;
            }
            else
            {
                Box = Context.Target as FurnitureItem;
            }
            if (Context == null || Box == null || Context.Other != null || !FurnitureUse.IsScreen(Box))
            {
                return;
            }

            PlayerCharacter Who = Context.Actor;
            MapInfo Map = Context.Area;
            if (!Box.Open)
            {
                Choices.Add(new InteractionChoice { Label = "Open TV", Order = 30, Run = () => LifeOrder.Power(Who, Box, Map, true) });
                return;
            }

            Choices.Add(new InteractionChoice { Label = "Watch", Order = 31, Run = () => LifeOrder.Watch(Who, Box, Map) });
            Choices.Add(new InteractionChoice { Label = "Close TV", Order = 32, Run = () => LifeOrder.Power(Who, Box, Map, false) });
        }
    }

    public class WatchShowAction : LifeSimStep
    {
        readonly bool Sitting;
        readonly double Seconds;
        readonly int FunRelief;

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
        }

        protected override bool CanUseFurniture(FurnitureItem Furniture)
        {
            bool OpenCondition = Furniture.Open;

            if (OpenCondition)
            {
                Microsoft.Xna.Framework.Vector3 SelectedVector3BeforeSelection = LifeOrder.PieceToLocal(Owner, Furniture, Owner.Position);
                Pose CurrentPoseBeforeSelection = Owner.CurrentPose;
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

        protected override void OnFinished()
        {
            Owner.Fun = System.Math.Max(0, Owner.Fun - FunRelief);
        }

        protected override AutomatedAction Copy()
        {
            return new WatchShowAction(Owner, Sitting, Seconds, FunRelief);
        }
    }
}
