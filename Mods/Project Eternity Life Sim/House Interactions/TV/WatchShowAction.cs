using Microsoft.Xna.Framework;
using System;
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
                Choices.Add(new InteractionChoice { Label = "Open TV", Order = 30, Run = () => WatchShowInteraction.QueuePowerChange(Who, Box, Map, true) });
                return;
            }

            Choices.Add(new InteractionChoice { Label = "Watch", Order = 31, Run = () => WatchShowInteraction.QueueWatch(Who, Box, Map) });
            Choices.Add(new InteractionChoice { Label = "Close TV", Order = 32, Run = () => WatchShowInteraction.QueuePowerChange(Who, Box, Map, false) });
        }

        public static bool QueueWatch(PlayerCharacter Character, FurnitureItem Screen, MapInfo Map)
        {
            if (Character == null || Screen == null)
            {
                return false;
            }

            if (Map == null)
            {
                Map = Character.SharedMapContex.CurrentMapInfo;
            }
            Vector3 ViewerPosition = ChunkOrigin.ChunkToPiece(Character, Screen, Character.Position);
            if (FurnitureUse.CanWatchFrom(Screen, ViewerPosition, Character.Movement.CurrentPose, FurnitureUse.Spacing(Map)))
            {
                MapInfo CharacterArea = Character.SharedMapContex.CurrentMapInfo;
                Character.Orders.GiveOrder("Watch", StanceSequence.Splice(
                    Character.Movement.CurrentPose,
                    new List<AutomatedAction> { FurnitureUse.AtCurrentSeat(new WatchShowAction(Character, true).AtFurniture(Screen, Map, ChunkOrigin.Rebase(Character.Position, CharacterArea, Map)), Character, FurnitureUse.GetRoomFurniture(Map, Screen)) }));
                return true;
            }

            float Tile = FurnitureUse.Spacing(Map);
            IList<FurnitureItem> ListRoom = FurnitureUse.GetRoomFurniture(Map, Screen);
            IList<PlayerCharacter> ListPeople;

            if (Map != null)
            {
                ListPeople = Map.People;
            }
            else
            {
                ListPeople = null;
            }
            List<UseSpot> ListSpots = FurnitureUse.Choices(Screen, ListRoom, ListPeople, Character, Tile);
            for (int S = 0; S < ListSpots.Count; S++)
            {
                UseSpot Spot = ListSpots[S];
                List<AutomatedAction> ListSteps = new List<AutomatedAction>();
                PlacedPiece Frame;
                if (Spot.Seat == null)
                {
                    Frame = Screen;
                }
                else
                {
                    Frame = Spot.Seat;
                }
                Vector3 Point = ChunkOrigin.PieceToChunk(Map, Frame, Spot.Point);
                Vector3 Approach = Point;
                if (Spot.Seat != null)
                {
                    Approach = SeatMotion.Approach(Spot.Seat.Interaction, Point, Spot.Seat.Angle, Spot.Seat.Length);
                }
                if (!CharacterJourney.AppendTravelSteps(Character, Map, Approach, ListSteps, null, Spot.Seat))
                {
                    continue;
                }

                LifeSimStep Watch = new WatchShowAction(Character, Spot.Sitting).AtFurniture(Screen, Map, Point);
                if (Spot.Seat != null)
                {
                    Watch.AtSeat(Spot.Seat, Spot.Point);
                }

                ListSteps.Add(Watch);
                Character.Orders.GiveOrder("Watch", StanceSequence.Splice(Character.Movement.CurrentPose, ListSteps));
                return true;
            }

            Character.Logs.AddLog("Could not watch: no reachable viewing spot is available.");
            return false;
        }

        public static bool QueuePowerChange(PlayerCharacter Character, FurnitureItem Furniture, MapInfo Map, bool Open)
        {
            if (Character == null || Furniture == null)
            {
                return false;
            }

            if (Map == null)
            {
                Map = Character.SharedMapContex.CurrentMapInfo;
            }
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!CharacterJourney.AppendTravelSteps(Character, Map, ChunkOrigin.PieceToChunk(Map, Furniture, Furniture.Beside()), ListSteps, FurnitureUse.GetFurnitureNavigationCuts(Furniture, Map)))
            {
                return false;
            }

            ListSteps.Add(new ScreenPowerAction(Character, Furniture, Open, Map).AtFurniture(Furniture, Map, ChunkOrigin.PieceToChunk(Map, Furniture, Furniture.Beside())));
            string GoalName;

            if (Open)
            {
                GoalName = "Open TV";
            }
            else
            {
                GoalName = "Close TV";
            }

            Character.Orders.GiveOrder(GoalName, ListSteps);
            return true;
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
