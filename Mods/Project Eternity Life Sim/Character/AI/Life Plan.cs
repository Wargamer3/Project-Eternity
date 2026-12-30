using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class LifePlan
    {
        // Adds the walk that brings the owner within reach of the other character. False when they cannot meet or no route leads there.
        public static bool AppendMeetingTravel(PlayerCharacter Owner, PlayerCharacter Other, List<AutomatedAction> ListSteps)
        {
            if (!SocialStep.CanMeet(Owner, Other))
            {
                return false;
            }

            if (SocialStep.InReach(Owner, Other))
            {
                return true;
            }

            MapInfo Chunk;
            if (Other.SharedMapContex == null)
            {
                Chunk = null;
            }
            else
            {
                Chunk = Other.SharedMapContex.CurrentMapInfo;
            }
            if (Chunk == null)
            {
                return false;
            }

            Vector3[] ArrayOffsets = { new Vector3(20f, 0f, 0f), new Vector3(-20f, 0f, 0f),
                new Vector3(0f, 20f, 0f), new Vector3(0f, -20f, 0f) };
            foreach (Vector3 ActiveOffset in ArrayOffsets)
            {
                Vector3 Spot = Other.Position + ActiveOffset;
                List<AutomatedAction> ListTravel = new List<AutomatedAction>();
                if (GetWayTo(Owner, Chunk, Spot, ListTravel))
                {
                    ListSteps.AddRange(ListTravel);
                    return true;
                }
            }

            return false;
        }

        // The way to a spot of the same chunk or of another one, whatever the owner knows of the ground between them.
        private static bool GetWayTo(PlayerCharacter Owner, MapInfo Chunk, Vector3 Spot, List<AutomatedAction> ListTravel)
        {
            if (Chunk != Owner.SharedMapContex.CurrentMapInfo)
            {
                return CharacterJourney.AppendTravelSteps(Owner, Chunk, Spot, ListTravel, null, null, false);
            }

            ListTravel.AddRange(GoTo(Owner, Chunk, Spot));
            return HasRouteTo(Owner, Chunk, Spot, ListTravel);
        }

        public static bool HasRouteTo(PlayerCharacter Owner, MapInfo Chunk, Vector3 Position, List<AutomatedAction> Travel)
        {
            if (Chunk == null || Owner.SharedMapContex == null)
            {
                return true;
            }

            if (Owner.SharedMapContex.CurrentMapInfo != Chunk)
            {
                return Travel.Count > 0;
            }

            foreach (AutomatedAction PlannedTravelAction in Travel)
            {
                FollowPath Path = PlannedTravelAction as FollowPath;
                if (Path != null && Path.Segments.Count > 0)
                {
                    return true;
                }

                if (PlannedTravelAction is DriveLegAction)
                {
                    return true;
                }
            }

            return GroundController.IsAtGroundDestination(Owner.Position, Position, 0.1f);
        }

        public static bool KnowsDoor(PlayerCharacter Owner, string DoorName)
        {
            return FindDoor(Owner, DoorName) != null;
        }

        public static bool CanOpen(PlayerCharacter Owner, string DoorName)
        {
            BelievedObject Door = FindDoor(Owner, DoorName);
            return Door != null && Door.State == PassageState.Closed;
        }

        public static bool CanLock(PlayerCharacter Owner, string DoorName)
        {
            BelievedObject Door = FindDoor(Owner, DoorName);
            return Door != null && Door.State != PassageState.Broken && Door.State != PassageState.Locked;
        }

        public static bool CanUnlock(PlayerCharacter Owner, string DoorName)
        {
            BelievedObject Door = FindDoor(Owner, DoorName);
            return Door != null && Door.State == PassageState.Locked && DoorOpening.CanUnlock(Owner, Door);
        }

        public static bool CanBreak(PlayerCharacter Owner, string DoorName)
        {
            BelievedObject Door = FindDoor(Owner, DoorName);
            return Door != null && Door.State != PassageState.Broken;
        }

        public static List<AutomatedAction> UseDoor(PlayerCharacter Owner, string DoorName, string Interaction)
        {
            return UseDoor(Owner, DoorName, Interaction, DoorOpenManner.Normally);
        }

        public static List<AutomatedAction> UseDoor(PlayerCharacter Owner, string DoorName, string Interaction, DoorOpenManner Manner)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            BelievedObject Door = FindDoor(Owner, DoorName);
            if (Door == null || !Allowed(Owner, Door, Interaction))
            {
                return ListSteps;
            }

            bool Elsewhere = Door.Chunk != null && Owner.SharedMapContex != null && Door.Chunk != Owner.SharedMapContex.CurrentMapInfo;
            List<AutomatedAction> ListTravel = GoTo(Owner, Door.Chunk, Door.LocalPosition);
            if (Elsewhere && ListTravel.Count == 0)
            {
                return ListSteps;
            }

            ListSteps.AddRange(ListTravel);
            bool Running = DoorOpening.ArrivingAtARun(ListTravel);
            string StepName = Interaction;
            PassageState Result = PassageState.Open;
            double Seconds = 0.3;
            if (Interaction == "Lock Door")
            {
                Result = PassageState.Locked;
            }
            else if (Interaction == "Unlock Door")
            {
                Result = PassageState.Closed;
            }
            else if (Interaction == "Break Door")
            {
                Result = PassageState.Broken;
                Seconds = DoorOpening.Seconds(DoorOpenManner.Bash, Running);
            }
            else
            {
                StepName = DoorOpening.StepName(Manner);
                Result = PassageState.Open;
                Seconds = DoorOpening.Seconds(Manner, Running);
            }

            ListSteps.Add(new DoorInteractionAction(Owner, Door, StepName, Result, Seconds));
            return StanceSequence.Splice(Owner.Movement.CurrentPose, ListSteps);
        }

        static bool Allowed(PlayerCharacter Owner, BelievedObject Door, string Interaction)
        {
            if (Interaction == "Lock Door")
            {
                return Door.State != PassageState.Broken && Door.State != PassageState.Locked;
            }

            if (Interaction == "Unlock Door")
            {
                return Door.State == PassageState.Locked && DoorOpening.CanUnlock(Owner, Door);
            }

            if (Interaction == "Break Door")
            {
                return Door.State != PassageState.Broken;
            }

            return Door.State == PassageState.Closed;
        }

        // The character's Move behaviors decide how it travels: the destination becomes its Move objective and the plan comes from the Move goal.
        public static List<AutomatedAction> GoTo(PlayerCharacter Owner, MapInfo TargetChunk, Vector3 TargetPosition)
        {
            Owner.AI.SetObjective(CharacterAI.MoveGoal, TargetPosition);
            Owner.AI.SetObjective(CharacterAI.MoveChunkObjective, TargetChunk);
            List<AutomatedAction> ListTravel = Owner.AI.GetPlanForGoal(CharacterAI.MoveGoal);
            Owner.AI.ClearObjective(CharacterAI.MoveGoal);
            Owner.AI.ClearObjective(CharacterAI.MoveChunkObjective);
            return ListTravel;
        }

        // The route on foot the character believes leads there. Empty when it knows no route. Running and Pace only apply to the leg inside the chunk it stands in.
        public static List<AutomatedAction> PlanRoute(PlayerCharacter Owner, MapInfo TargetChunk, Vector3 TargetPosition, bool Running, float Pace)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            MapInfo Here = Owner.SharedMapContex.CurrentMapInfo;
            List<PathSegment> ListDungeonWay = WorldStream.DungeonPlaces.GetWay(Owner, TargetChunk, TargetPosition);
            if (ListDungeonWay.Count > 0)
            {
                GroundGait.Apply(ListDungeonWay, Running, Owner.Movement.Body);
                FollowPath DungeonPath = new FollowPath(Owner, ListDungeonWay, Here);
                DungeonPath.Pace = Pace;
                ListSteps.Add(DungeonPath);
                return ListSteps;
            }

            List<ChunkHop> ListHops = new List<ChunkHop>();
            if (TargetChunk != null && Here != null && TargetChunk != Here && TargetChunk.MapMapContainer != null)
            {
                BuildingZone Stay = BuildingZones.Shared(Here, Owner.Position.X, Owner.Position.Y, TargetChunk, TargetPosition.X, TargetPosition.Y);
                if (Stay != null)
                {
                    ListHops = BuildingZones.Walk(Stay, Here, TargetChunk);
                }
                else
                {
                    ListHops = new InterMapMovementAlgorithm().FindHops(Here, TargetChunk.MapMapContainer.AreaName, Owner.AI.Belief);
                }
            }

            if (ListHops.Count > 0)
            {
                if (CharacterJourney.AppendChunkJourney(Owner, ListHops, TargetPosition, TargetChunk, ListSteps))
                {
                    return ListSteps;
                }

                return new List<AutomatedAction>();
            }

            MapInfo Local;

            if (TargetChunk != null)
            {
                Local = TargetChunk;
            }
            else
            {
                Local = Here;
            }
            if (Local == null || (TargetChunk != null && Here != null && TargetChunk != Here))
            {
                return ListSteps;
            }

            FollowPath Path = Owner.Navigation.PlanPathWithGait(Local, TargetPosition, Running);
            Path.Pace = Pace;
            if (Path.Segments.Count > 0)
            {
                ListSteps.Add(Path);
            }

            return ListSteps;
        }

        static BelievedObject FindDoor(PlayerCharacter Owner, string DoorName)
        {
            if (Owner == null || Owner.AI.Belief == null || string.IsNullOrEmpty(DoorName))
            {
                return null;
            }

            BelievedObject Door = Owner.AI.Belief.FindObject(DoorName);
            if (Door == null)
            {
                Door = Owner.AI.Belief.FindTagged(DoorName);
            }

            return Door;
        }
    }
}
