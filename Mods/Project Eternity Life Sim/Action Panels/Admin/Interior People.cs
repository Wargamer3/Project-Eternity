using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The people side of the interior check: who lives, works or stands in the building, whether its bar is served, who sits on
    // or holds each seat, and where characters stand to use its props. Gathered again every frame while shown.
    sealed class InteriorPeople
    {
        public readonly List<InteriorPerson> ListPeople;
        readonly List<PlayerCharacter> ListBodies;
        readonly Dictionary<string, PlayerCharacter> DicBodyById;
        Structure House;
        double Hour;

        public InteriorPeople()
        {
            ListPeople = new List<InteriorPerson>();
            ListBodies = new List<PlayerCharacter>();
            DicBodyById = new Dictionary<string, PlayerCharacter>();
        }

        public void Gather(Structure House, double Hour)
        {
            this.House = House;
            this.Hour = Hour;
            ListPeople.Clear();
            ListBodies.Clear();
            DicBodyById.Clear();
            if (ChunkCross.Maps != null)
            {
                foreach (MapInfo ActiveChunk in ChunkCross.Maps)
                {
                    if (ActiveChunk.People == null)
                    {
                        continue;
                    }
                    foreach (PlayerCharacter ActiveBody in ActiveChunk.People)
                    {
                        ListBodies.Add(ActiveBody);
                        if (!string.IsNullOrEmpty(ActiveBody.TownPersonId))
                        {
                            DicBodyById[ActiveBody.TownPersonId] = ActiveBody;
                        }
                    }
                }
            }
            if (TownLife.Book == null)
            {
                return;
            }

            BuildingZone Lot = House.Lot;
            foreach (TownPerson Resident in TownLife.Book.People)
            {
                PlayerCharacter Body;
                DicBodyById.TryGetValue(Resident.Id, out Body);
                bool LivesHere = Lot != null && Resident.HomeLotId == Lot.Id;
                bool WorksHere = Lot != null && Resident.WorkLotId == Lot.Id;
                Vector3 Feet;
                bool IsHere = Body != null && GetWorldFeet(Body, out Feet) && Contains(Feet);
                if (LivesHere || WorksHere || IsHere)
                {
                    ListPeople.Add(new InteriorPerson(Resident, Body, LivesHere, WorksHere, IsHere));
                }
            }
        }

        public int IndexOf(string PersonId)
        {
            for (int P = 0; P < ListPeople.Count; P++)
            {
                if (ListPeople[P].Person.Id == PersonId)
                {
                    return P;
                }
            }
            return -1;
        }

        static bool GetWorldFeet(PlayerCharacter Body, out Vector3 Feet)
        {
            Feet = Vector3.Zero;
            if (Body.SharedMapContex == null || Body.SharedMapContex.CurrentMapInfo == null)
            {
                return false;
            }
            Vector3 Corner = ChunkOrigin.Shift(Body.SharedMapContex.CurrentMapInfo);
            Feet = new Vector3(Corner.X + Body.Position.X, Corner.Z + Body.Position.Y, Body.Position.Z);
            return true;
        }

        bool Contains(Vector3 Feet)
        {
            if (House.Lot != null)
            {
                return House.Lot.ContainsWorld(Feet.X, Feet.Y);
            }
            BoundingBox Box = House.Bounds;
            return Feet.X >= Box.Min.X && Feet.X <= Box.Max.X && Feet.Y >= Box.Min.Y && Feet.Y <= Box.Max.Y;
        }

        public string GetPersonLabel(InteriorPerson Entry)
        {
            string Label = Entry.Person.Name;
            if (Entry.WorksHere)
            {
                Label += " - " + TownPerson.GetJobName(Entry.Person.Job);
                if (Entry.Person.IsOnShift(Hour))
                {
                    Label += " on duty";
                }
                else
                {
                    Label += " off duty";
                }
            }
            if (Entry.LivesHere)
            {
                Label += " - lives here";
            }
            if (Entry.Body == null)
            {
                return Label + " - not loaded";
            }
            if (!Entry.IsHere)
            {
                return Label + " - away";
            }
            return Label;
        }

        // What the person is doing and why, for the hint line.
        public string GetPersonDetails(InteriorPerson Entry)
        {
            string Details = Entry.Person.Name + ": " + WorkSchedule.GetDutyLabel(Entry.Person, Hour) + ".";
            if (Entry.Body == null)
            {
                return Details + " Not in a loaded chunk.";
            }
            if (!string.IsNullOrEmpty(Entry.Body.Orders.CurrentGoal))
            {
                Details += " Doing: " + Entry.Body.Orders.CurrentGoal + ".";
            }
            AIDecisionTrace Decision = Entry.Body.AISelection.LastAIDecision;
            if (Decision != null && !string.IsNullOrEmpty(Decision.Outcome))
            {
                Details += " Last decision: " + Decision.Outcome;
            }
            return Details;
        }

        // Who sits on the seat or holds it. Returns an empty name when the seat is free.
        string GetSeatUser(FurnitureItem Seat, out bool Sitting)
        {
            Sitting = false;
            foreach (PlayerCharacter ActiveBody in ListBodies)
            {
                SeatMotion Seating = ActiveBody.Movement.Seating;
                if (Seating.Active && Seating.Chair != null && Seating.Chair.Furniture == Seat)
                {
                    Sitting = true;
                    return ActiveBody.Name;
                }
            }
            foreach (LifeSimStep Holder in Seat.Reservations)
            {
                if (Holder.ReservationCurrent)
                {
                    return Holder.Owner.Name;
                }
            }
            return string.Empty;
        }

        Vector3 ToRender(Vector3 Local)
        {
            return new Vector3(Convert.ToSingle(House.OriginX + Local.X), Local.Z, Convert.ToSingle(House.OriginY + Local.Y));
        }

        static Vector3 WorldToRender(Vector3 World)
        {
            return new Vector3(World.X, World.Z, World.Y);
        }

        public void Draw(CustomSpriteBatch Batch, EditorRing Ring, string SelectedId)
        {
            Vector3 Lift = new Vector3(0f, 24f, 0f);
            foreach (FurnitureItem Furnishing in House.Furniture)
            {
                if (Furnishing.Kind == BoxKind.DoorLeaf || string.IsNullOrEmpty(Furnishing.Interaction))
                {
                    continue;
                }
                Vector3 At = ToRender(Furnishing.Position);
                if (TavernLife.ServesDrinks(Furnishing.Interaction))
                {
                    bool Served;
                    string Service = TavernLife.DescribeService(Furnishing, Hour, out Served);
                    Color Ink = Color.OrangeRed;
                    if (Served)
                    {
                        Ink = Color.LimeGreen;
                    }
                    Ring.Draw(Batch, At, Math.Max(Furnishing.Width, Furnishing.Length) * .5f, Ink);
                    Ring.DrawLabel(Batch, At + Lift, Service, Ink);
                }
                else if (FurnitureUse.IsSeat(Furnishing))
                {
                    bool Sitting;
                    string User = GetSeatUser(Furnishing, out Sitting);
                    Color Ink = Color.LimeGreen;
                    if (Sitting)
                    {
                        Ink = Color.Red;
                        Ring.DrawLabel(Batch, At + Lift, User + " sits here", Ink);
                    }
                    else if (User.Length > 0)
                    {
                        Ink = Color.Orange;
                        Ring.DrawLabel(Batch, At + Lift, "Held by " + User, Ink);
                    }
                    Ring.Draw(Batch, At, Math.Max(6f, Math.Min(Furnishing.Width, Furnishing.Length) * .5f), Ink);
                    continue;
                }
                Ring.Draw(Batch, ToRender(Furnishing.Beside()), 4f, Color.MediumAquamarine);
            }

            foreach (InteriorPerson Entry in ListPeople)
            {
                DrawPerson(Batch, Ring, Entry, Entry.Person.Id == SelectedId);
            }
        }

        // The person's body, their bed when they live here and their post when they work here, with a line to where they belong
        // now when selected.
        void DrawPerson(CustomSpriteBatch Batch, EditorRing Ring, InteriorPerson Entry, bool Selected)
        {
            TownPerson Resident = Entry.Person;
            Color Ink = Color.White;
            if (Selected)
            {
                Ink = Color.Cyan;
            }
            bool HasFeet = false;
            Vector3 Feet = Vector3.Zero;
            if (Entry.Body != null && GetWorldFeet(Entry.Body, out Feet))
            {
                HasFeet = true;
                Ring.Draw(Batch, WorldToRender(Feet), PhysicsManager.CharacterRadius, Ink);
                Ring.DrawLabel(Batch, WorldToRender(Feet) + new Vector3(0f, 40f, 0f), Resident.Name, Ink);
            }
            bool HasBed = Entry.LivesHere && House.Lot != null && House.Lot.Structure == House;
            if (HasBed)
            {
                Ring.Draw(Batch, ToRender(Resident.HomeBedPosition), 10f, Color.Plum);
                Ring.DrawLabel(Batch, ToRender(Resident.HomeBedPosition) + new Vector3(0f, 16f, 0f), "Bed: " + Resident.Name, Color.Plum);
            }
            Vector3 WorldPost = Vector3.Zero;
            bool HasPost = Entry.WorksHere && Resident.HasJob() && WorkSchedule.GetPost(Resident, House.Lot, out WorldPost);
            if (HasPost)
            {
                Ring.Draw(Batch, WorldToRender(WorldPost), 10f, Color.Gold);
                Ring.DrawLabel(Batch, WorldToRender(WorldPost) + new Vector3(0f, 16f, 0f), "Post: " + Resident.Name + " " + Resident.GetShiftLabel(), Color.Gold);
            }
            if (!Selected || !HasFeet)
            {
                return;
            }
            if (HasPost && Resident.IsOnShift(Hour))
            {
                Ring.DrawSegment(Batch, WorldToRender(Feet), WorldToRender(WorldPost), Color.Cyan);
            }
            else if (HasBed)
            {
                Ring.DrawSegment(Batch, WorldToRender(Feet), ToRender(Resident.HomeBedPosition), Color.Cyan);
            }
        }
    }
}
