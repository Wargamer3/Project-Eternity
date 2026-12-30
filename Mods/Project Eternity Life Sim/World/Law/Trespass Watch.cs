using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At night, someone of the household who is in the home of people who didn't invite them is an intruder for whoever sees them there.
    public sealed class TrespassWatch
    {
        private const double SecondsBetween = 1d;
        private const double WarnedHours = 8d;
        private const string WarnedMemory = "Intruder";
        private const string Reproach = "What are you doing in here? Get out!";
        private const double ReproachSeconds = 3d;

        private double SecondsLeft;

        public void Advance(NavMapGameManager Manager, double Seconds)
        {
            SecondsLeft -= Seconds;
            if (SecondsLeft > 0d || !Manager.HasCrimes || DayLight.IsDay(Manager.Clock.Hour) || WorldStream.Lots == null)
            {
                return;
            }

            SecondsLeft = SecondsBetween;
            foreach (PlayerOverseer LocalPlayer in Manager.ListLocalPlayer)
            {
                foreach (PlayerCharacter Visitor in LocalPlayer.ListControlledCharacter)
                {
                    Watch(Visitor);
                }
            }
        }

        private static void Watch(PlayerCharacter Visitor)
        {
            MapInfo Chunk = Visitor.SharedMapContex.CurrentMapInfo;
            if (Chunk == null || Visitor.Combat.CombatEncounter != null)
            {
                return;
            }

            Vector3 Corner = ChunkOrigin.Shift(Chunk);
            foreach (PlayerCharacter Resident in TownLife.GetAwakeResidents())
            {
                TownPerson Host = TownLife.Book.Find(Resident.TownPersonId);
                if (Host.HomeLotId == 0 || Visitor.Lodging.IsWelcomeAt(Host.HomeLotId) || Resident.Combat.RememberedCreatures.Remembers(WarnedMemory, Visitor, Resident.SimHour))
                {
                    continue;
                }

                BuildingZone Home = WorldStream.Lots.Find(Host.HomeLotId);
                bool IsInside = Home != null && Home.ContainsWorld(Visitor.Position.X + Corner.X, Visitor.Position.Y + Corner.Z);
                if (IsInside && AttitudeRules.GetAttitude(Resident, Visitor) < Attitudes.Friendly && WitnessSight.CanWitness(Resident, Visitor))
                {
                    Resident.Combat.RememberedCreatures.Remember(WarnedMemory, Visitor, Resident.SimHour + WarnedHours);
                    SpeechBubbles.Say(Resident, Reproach, ReproachSeconds);
                    Law.Commit(CrimeKinds.Trespass, Visitor, Resident, true, new List<PlayerCharacter>());
                }
            }
        }
    }
}
