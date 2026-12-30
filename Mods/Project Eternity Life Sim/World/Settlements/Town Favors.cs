using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the household does for the towns: it brings what they lack, fights those who threaten them and frees those who were taken.
    public static class TownFavors
    {
        public static bool HasRequest(TownPerson Resident)
        {
            return GetRequest(Resident) != null;
        }

        // What the resident asked for, or null.
        public static TownRequest GetRequest(TownPerson Resident)
        {
            foreach (TownRequest ActiveRequest in TownLife.Book.ListRequest)
            {
                if (ActiveRequest.PersonId == Resident.Id)
                {
                    return ActiveRequest;
                }
            }

            return null;
        }

        // The requests of the residents of the town.
        public static List<TownRequest> GetRequests(int Town)
        {
            List<TownRequest> ListTownRequest = new List<TownRequest>();
            foreach (TownRequest ActiveRequest in TownLife.Book.ListRequest)
            {
                if (TownLife.Book.Find(ActiveRequest.PersonId).Town == Town)
                {
                    ListTownRequest.Add(ActiveRequest);
                }
            }

            return ListTownRequest;
        }

        public static void Advance(double Hours)
        {
            for (int R = TownLife.Book.ListRequest.Count - 1; R >= 0; R--)
            {
                TownRequest ActiveRequest = TownLife.Book.ListRequest[R];
                TownPerson Resident = TownLife.Book.Find(ActiveRequest.PersonId);
                ActiveRequest.HoursLeft -= Hours;
                if (ActiveRequest.HoursLeft <= 0d || Resident == null || Resident.IsDead)
                {
                    TownLife.Book.ListRequest.RemoveAt(R);
                }
            }
        }

        // The town thinks better of the household, and so do those who follow it.
        public static void Thank(TownRecord Town, ReputationDeeds Favor)
        {
            TownLife.ReceiveDeed(Town.Name, Favor);
            Companions.NoteFavor(Favor);
        }

        // Those who fought off the enemies of a town in it did it a favor.
        public static void NoteFight(OverworldEncounter Encounter)
        {
            PlayerCharacter Defender = null;
            bool HasBeatenFoe = false;
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && AttitudeRules.IsOfHousehold(Combatant))
                {
                    Defender = Combatant;
                }
                else if (Combatant.Combat.Side == SkirmishSide.Monster && Combatant.Combat.Owner == null)
                {
                    if (Combatant.CurrentHP > 0)
                    {
                        return;
                    }

                    HasBeatenFoe = true;
                }
            }

            if (Defender == null || !HasBeatenFoe)
            {
                return;
            }

            int Town = TownLife.GetTownAround(Defender);
            if (Town >= 0)
            {
                Thank(TownLife.Book.Towns[Town], ReputationDeeds.ModerateFavor);
            }
        }

        // Someone who comes home from a dungeon is thanked for by the nearest town.
        public static void NoteRescue(PlayerCharacter Saver)
        {
            Vector3 Corner = ChunkOrigin.Shift(Saver.SharedMapContex.CurrentMapInfo);
            Vector2 Here = new Vector2(Saver.Position.X + Corner.X, Saver.Position.Y + Corner.Z);
            TownRecord NearestTown = null;
            float NearestDistance = float.MaxValue;
            foreach (TownRecord ActiveTown in TownLife.Book.Towns)
            {
                float Distance = Vector2.Distance(Here, new Vector2(ActiveTown.X, ActiveTown.Z));
                if (Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    NearestTown = ActiveTown;
                }
            }

            if (NearestTown != null)
            {
                Thank(NearestTown, ReputationDeeds.ModerateFavor);
            }
        }
    }
}
