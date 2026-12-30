using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The three ways out for someone the guards stop: to pay, to follow them to the cell, or to fight them. They fight to capture.
    public static class Arrest
    {
        private const int CoinsPerHour = 5;
        private const double ShortestHours = 4d;
        private const double LongestHours = 72d;
        private const double FeudHours = 4d;
        // What resisting the guards adds to the fine.
        private const int ResistingFine = 20;

        public static void Pay(PlayerCharacter Suspect, PlayerCharacter Guard)
        {
            TownRecord Town = GuardRules.GetTown(Guard);
            int Fine = GuardRules.GetFine(Guard, Suspect);
            HouseholdPurse.Pay(Suspect, Fine);
            Settle(Town, Suspect.Disguise.Hides(Guard));
            TownLife.TellPlayers("You paid " + Fine + " coins to " + Town.Name + ".");
        }

        public static double GetHours(int Fine)
        {
            return Math.Clamp(Convert.ToDouble(Fine) / CoinsPerHour, ShortestHours, LongestHours);
        }

        // The character spends hours in a cell of the village hall and comes out with nothing left to pay.
        public static void Jail(PlayerCharacter Suspect, PlayerCharacter Guard)
        {
            TownRecord Town = GuardRules.GetTown(Guard);
            string Lost = StolenGoods.Seize(Suspect, Guard);
            if (Suspect.Disguise.IsWorn)
            {
                Lost += Unmask(Suspect, Town);
            }

            double Hours = GetHours(GuardRules.GetFine(Town, false));
            Settle(Town, false);
            WakeUp(Suspect);
            Release(Suspect, Guard);
            TownLife.Game.PassHours(Hours);
            TownLife.TellPlayers("You spent " + WorldTimeText.GetText(Hours) + " in a cell of " + Town.Name + "." + Lost);
        }

        // Nobody keeps a disguise in a cell: the household answers for what the stranger did. Returns what to tell the player, with a space before it.
        private static string Unmask(PlayerCharacter Suspect, TownRecord Town)
        {
            Town.Law.Fine += Town.Law.StrangerFine;
            Town.Law.WantedHours = Math.Max(Town.Law.WantedHours, Town.Law.StrangerWantedHours);
            Settle(Town, true);
            Suspect.Disguise.TakeOff();
            return " The guards saw through your disguise.";
        }

        // Whoever fell in the fight is back on their feet, with half their Hit Points.
        private static void WakeUp(PlayerCharacter Suspect)
        {
            if (Suspect.Combat.CombatEncounter != null)
            {
                TownLife.Game.Encounters.End(TownLife.Game, Suspect.Combat.CombatEncounter);
            }

            if (Suspect.CurrentHP <= 0)
            {
                Suspect.Combat.DyingValue = 0;
                Suspect.Combat.KnockedOut = false;
                Suspect.CurrentHP = Math.Max(1, Suspect.MaxHP / 2);
                Suspect.Orders.RecoverFromIncapacitation();
            }
        }

        // In front of the village hall, or where the guard stands in a town that has none.
        private static void Release(PlayerCharacter Suspect, PlayerCharacter Guard)
        {
            BuildingZone Hall = LawPlaces.GetNearestHall(Guard);
            if (Hall == null)
            {
                return;
            }

            Vector2 Outward = Vector2.Normalize(new Vector2(Hall.Door.X, Hall.Door.Y));
            float WorldX = Convert.ToSingle(Hall.OriginX) + Hall.Door.X + Outward.X * PracticeMath.UnitsPerMeter * 2f;
            float WorldY = Convert.ToSingle(Hall.OriginY) + Hall.Door.Y + Outward.Y * PracticeMath.UnitsPerMeter * 2f;
            MapInfo Chunk = ChunkCross.At(WorldX, WorldY);
            if (Chunk == null || Chunk.Heights == null)
            {
                return;
            }

            Vector3 Corner = ChunkOrigin.Shift(Chunk);
            ChunkCross.Settle(Suspect, WorldX, WorldY, HeightField.Stand(Chunk, WorldX - Corner.X, WorldY - Corner.Z));
            Suspect.Movement.SetPosition(Suspect.Position);
        }

        public static void Resist(PlayerCharacter Suspect, PlayerCharacter Guard)
        {
            TownRecord Town = GuardRules.GetTown(Guard);
            if (Suspect.Disguise.Hides(Guard))
            {
                Town.Law.StrangerFine += ResistingFine;
            }
            else
            {
                Town.Law.Fine = GuardRules.GetFine(Town, false) + ResistingFine;
            }

            foreach (PlayerCharacter NearbyGuard in GuardRules.GetGuards(Town, Suspect))
            {
                NearbyGuard.RelationshipWith(Suspect).StartFeud(NearbyGuard.SimHour + FeudHours);
            }
        }

        // The town has nothing left against the household, or against the stranger, but its opinion.
        private static void Settle(TownRecord Town, bool IsStranger)
        {
            Town.Law.AlertHours = 0d;
            if (IsStranger)
            {
                Town.Law.StrangerFine = 0;
                Town.Law.StrangerWantedHours = 0d;
            }
            else
            {
                Town.Law.Fine = 0;
                Town.Law.WantedHours = 0d;
                Town.Law.PardonHours = Law.PardonHours;
            }

            foreach (PlayerCharacter Resident in TownLife.GetAwakeResidents())
            {
                foreach (CharacterRelationship Bond in Resident.DicRelationshipByCharacter.Values)
                {
                    if (AttitudeRules.IsOfHousehold(Bond.Other))
                    {
                        Bond.EndFeud();
                    }
                }
            }
        }
    }
}
