using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Who sees what someone does in the open: nothing solid stands between them, and it isn't too far, nor too dark.
    public static class WitnessSight
    {
        private const float DayMeters = 30f;
        private const float NightMeters = 8f;

        // The residents awake around the culprit who see them, the victim left out.
        public static List<PlayerCharacter> GetWitnesses(PlayerCharacter Culprit, PlayerCharacter Victim)
        {
            List<PlayerCharacter> ListWitness = new List<PlayerCharacter>();
            foreach (PlayerCharacter Resident in TownLife.GetAwakeResidents())
            {
                if (Resident != Victim && Resident != Culprit && CanWitness(Resident, Culprit))
                {
                    ListWitness.Add(Resident);
                }
            }

            return ListWitness;
        }

        public static bool CanWitness(PlayerCharacter Observer, PlayerCharacter Culprit)
        {
            MapInfo ObserverChunk = Observer.SharedMapContex.CurrentMapInfo;
            MapInfo CulpritChunk = Culprit.SharedMapContex.CurrentMapInfo;
            if (ObserverChunk == null || CulpritChunk == null || Observer.CurrentHP <= 0 || Observer.Movement.BedRest.Active || AttitudeRules.IsOfHousehold(Observer)
                || Companions.IsHired(Observer))
            {
                return false;
            }

            float LongestMeters = DayMeters;
            if (!DayLight.IsDay(WorkSchedule.GetHour(Culprit)))
            {
                LongestMeters = NightMeters;
            }

            float Distance = Vector3.Distance(Observer.Position, ChunkOrigin.Rebase(Culprit.Position, CulpritChunk, ObserverChunk));
            return Distance <= LongestMeters * PracticeMath.UnitsPerMeter && ConditionRules.SeesCreature(Observer, Culprit);
        }
    }
}
