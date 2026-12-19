using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Rests on the seat round after round until the sitter is comfortable, as sleep does with fatigue, so one sitting answers the need.
    public class SitAction : LifeSimStep
    {
        const double RoundSeconds = 0.4;
        const int ComfortRelief = 20;

        double RoundRemaining;

        public override Pose PoseNeeded => Pose.Sit;

        public override Pose PoseLeft => Pose.Sit;
        public SitAction(PlayerCharacter Owner)
            : base("Sit", Owner, RoundSeconds)
        {
            RoundRemaining = RoundSeconds;
        }

        protected override AutomatedAction Copy()
        {
            return new SitAction(Owner);
        }

        protected override bool AdvanceUse(GameTime Time)
        {
            RoundRemaining -= Time.ElapsedGameTime.TotalSeconds;
            while (RoundRemaining <= 0d && Owner.Comfort > 0)
            {
                Owner.Comfort = Math.Max(0, Owner.Comfort - ComfortRelief);
                RoundRemaining += RoundSeconds;
            }

            return Owner.Comfort > 0;
        }
    }

    /// <summary>
    /// Plans how a character reaches a free place on a seat and sits on it.
    /// </summary>
    public static class SitInteraction
    {
        public static bool QueueSit(PlayerCharacter Character, FurnitureItem Furniture, MapInfo Map)
        {
            if (Character == null || Furniture == null)
            {
                return false;
            }

            if (Map == null)
            {
                Map = Character.SharedMapContex.CurrentMapInfo;
            }
            List<AutomatedAction> ListSteps = BuildSeatPlan(Character, Furniture, Map, true);
            if (ListSteps == null)
            {
                return false;
            }

            Character.Orders.GiveOrder("Sit", StanceSequence.Splice(Character.Movement.CurrentPose, ListSteps));
            return true;
        }

        internal static List<AutomatedAction> BuildSeatPlan(PlayerCharacter Character, FurnitureItem Chair, MapInfo Map, bool ReportUnavailable)
        {
            return BuildSeatPlan(Character, Chair, Map, ReportUnavailable, out _);
        }

        internal static List<AutomatedAction> BuildSeatPlan(PlayerCharacter Character, FurnitureItem Chair, MapInfo Map, bool ReportUnavailable, out SeatMotion.Target Seat)
        {
            Seat = null;
            if (Map == null)
            {
                Map = Character.SharedMapContex.CurrentMapInfo;
            }

            // Already seated on it: she keeps her place instead of standing to walk to its approach and sitting down again.
            if (Character.Movement.Seating.SitsOn(Chair))
            {
                Seat = Character.Movement.Seating.Chair;
                return new List<AutomatedAction> { new SitAction(Character).AtFurniture(Seat.Furniture, Seat.Map, Seat.Point) };
            }

            IList<PlayerCharacter> Occupants = SeatOccupants(Map);
            CatalogItem Card = BuildCatalog.Find(Chair.Interaction);
            foreach (Vector3 SeatSpot in FurnitureUse.SeatSpots(Chair.Position, Chair.Width, Chair.Length, Chair.Angle, Card))
            {
                if (!FurnitureUse.Available(Chair, Character, SeatSpot) || FurnitureUse.Taken(SeatSpot, Occupants, Character, FurnitureUse.Spacing(Map), Chair))
                {
                    continue;
                }
                List<AutomatedAction> ListSteps = TravelToSeat(Character, Chair, Map, SeatSpot, out Seat);
                if (ListSteps != null)
                {
                    return ListSteps;
                }
            }
            if (ReportUnavailable)
            {
                if (Seat == null)
                {
                    Character.Logs.AddLog("Could not sit: every seat is occupied or reserved.");
                }
                else
                {
                    Character.Logs.AddLog("Could not sit: no free seat could be reached.");
                }
            }
            return null;
        }

        static List<AutomatedAction> TravelToSeat(PlayerCharacter Character, FurnitureItem Chair, MapInfo Map, Vector3 SeatSpot, out SeatMotion.Target Seat)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            Vector3 Point = ChunkOrigin.PieceToChunk(Map, Chair, SeatSpot);
            Vector3 Approach = SeatMotion.Approach(Chair.Interaction, Point, Chair.Angle, Chair.Length, Chair.Width, Map, Character.Movement.Body.OmittedObstacle);
            if (Map != null)
            {
                Vector3 ChunkCorner = ChunkOrigin.Shift(Map);
                MapInfo ApproachChunk = ChunkCross.At(ChunkCorner.X + Approach.X, ChunkCorner.Z + Approach.Y);
                if (ApproachChunk != null && ApproachChunk != Map)
                {
                    Point = ChunkOrigin.Rebase(Point, Map, ApproachChunk);
                    Approach = ChunkOrigin.Rebase(Approach, Map, ApproachChunk);
                    Map = ApproachChunk;
                }
            }

            Seat = new SeatMotion.Target(Chair, Map, Point);
            PlacedPiece Ignore = null;
            if (Chair.Floor > 0)
            {
                Ignore = Chair;
            }

            if (!CharacterJourney.AppendTravelSteps(Character, Map, Approach, ListSteps, null, Ignore, false))
            {
                return null;
            }

            ListSteps.Add(new SitAction(Character).AtFurniture(Chair, Map, Point));
            return ListSteps;
        }

        static IList<PlayerCharacter> SeatOccupants(MapInfo Area)
        {
            if (Area == null)
            {
                return null;
            }

            if (Area.Kind != GroundKind.Heightmap || ChunkCross.Maps == null || !ChunkCross.Maps.Contains(Area))
            {
                return Area.People;
            }

            List<PlayerCharacter> ListOccupants = new List<PlayerCharacter>();
            foreach (MapInfo ActiveChunk in ChunkCross.Maps)
            {
                if (ActiveChunk.Kind == GroundKind.Heightmap && ActiveChunk.People != null)
                {
                    ListOccupants.AddRange(ActiveChunk.People);
                }
            }

            return ListOccupants;
        }
    }
}
