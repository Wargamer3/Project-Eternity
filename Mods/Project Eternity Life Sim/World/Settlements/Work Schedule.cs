using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where townsfolk work and when. The innkeeper's post is behind the bar, other jobs wait at the lot entrance.
    public static class WorkSchedule
    {
        public static TownPerson GetPerson(PlayerCharacter Character)
        {
            if (TownLife.Book == null || Character == null || string.IsNullOrEmpty(Character.TownPersonId))
            {
                return null;
            }
            return TownLife.Book.Find(Character.TownPersonId);
        }

        public static double GetHour(PlayerCharacter Character)
        {
            if (Character.SharedMapContex == null || Character.SharedMapContex.RootMapContainer == null || Character.SharedMapContex.RootMapContainer.Clock == null)
            {
                return 12d;
            }
            return Character.SharedMapContex.RootMapContainer.Clock.Hour;
        }

        // The body works this job at this lot and its shift is running.
        public static bool IsOnDuty(PlayerCharacter Character, TownPerson.Jobs Job, BuildingZone Lot)
        {
            TownPerson Person = GetPerson(Character);
            return Person != null && Person.Job == Job && Person.WorkLotId == Lot.Id && Person.IsOnShift(GetHour(Character));
        }

        // The loaded character whose shift at this job is running at the lot, or null.
        public static PlayerCharacter FindWorkerOnDuty(TownPerson.Jobs Job, BuildingZone Lot)
        {
            foreach (MapInfo LoadedChunk in ChunkCross.Maps)
            {
                if (LoadedChunk.People == null)
                {
                    continue;
                }

                foreach (PlayerCharacter Resident in LoadedChunk.People)
                {
                    if (IsOnDuty(Resident, Job, Lot))
                    {
                        return Resident;
                    }
                }
            }

            return null;
        }

        // Whether the worker only stands at the post of the shift, free to serve someone.
        public static bool WaitsAtPost(PlayerCharacter Worker)
        {
            TownPerson Person = GetPerson(Worker);
            AIObjective Shift = Worker.Orders.TopObjective();
            return Person != null && Person.IsOnShift(GetHour(Worker)) && Shift != null && !Shift.IsPlayerOrder && Shift.ListRemainingStep.Count == 1 && Shift.ListRemainingStep[0] is WaitAction;
        }

        // The world point the worker stands on during the shift, with its height.
        public static bool GetPost(TownPerson Person, BuildingZone Workplace, out Vector3 WorldPost)
        {
            if (Person.Job == TownPerson.Jobs.Innkeeper && TavernLife.GetStaffSpot(Workplace, out WorldPost))
            {
                return true;
            }
            if (Workplace.Door == Vector3.Zero)
            {
                WorldPost = Vector3.Zero;
                return false;
            }
            WorldPost = new Vector3(Convert.ToSingle(Workplace.OriginX + Workplace.Door.X), Convert.ToSingle(Workplace.OriginY + Workplace.Door.Y), Workplace.Door.Z);
            return true;
        }

        public static string GetDutyLabel(TownPerson Person, double Hour)
        {
            if (!Person.HasJob())
            {
                return "No job";
            }
            string Workplace = "lot " + Person.WorkLotId;
            BuildingZone Lot = WorldStream.Lots.Find(Person.WorkLotId);
            if (Lot != null)
            {
                Workplace = Lot.Name;
            }
            string Label = TownPerson.GetJobName(Person.Job) + " at " + Workplace + ", " + Person.GetShiftLabel();
            if (Person.IsOnShift(Hour))
            {
                return Label + ", on duty";
            }
            return Label + ", off duty";
        }

        // The post of a worker whose shift is running, in the coordinates of the chunk the post stands in.
        // False when no shift is running for the character or its post is not loaded.
        public static bool GetShiftPost(PlayerCharacter Worker, out MapInfo PostChunk, out Vector3 Post)
        {
            PostChunk = null;
            Post = Vector3.Zero;
            TownPerson Person = GetPerson(Worker);
            if (Person == null || !Person.IsOnShift(GetHour(Worker)) || WorldStream.Lots == null)
            {
                return false;
            }

            BuildingZone Workplace = WorldStream.Lots.Find(Person.WorkLotId);
            Vector3 WorldPost;
            if (Workplace == null || Worker.SharedMapContex.CurrentMapInfo == null || !GetPost(Person, Workplace, out WorldPost))
            {
                return false;
            }

            PostChunk = ChunkCross.At(WorldPost.X, WorldPost.Y);
            if (PostChunk == null)
            {
                return false;
            }

            Vector3 Corner = ChunkOrigin.Shift(PostChunk);
            Post = new Vector3(WorldPost.X - Corner.X, WorldPost.Y - Corner.Z, WorldPost.Z);
            return true;
        }
    }
}
