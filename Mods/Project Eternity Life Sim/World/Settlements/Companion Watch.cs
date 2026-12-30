using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Keeps those who follow the household with it: whoever falls too far behind catches up in the footsteps of the one they follow.
    public sealed class CompanionWatch
    {
        private const double SecondsBetween = 1d;
        private const float FootstepMeters = 3f;
        private const int FootstepCount = 12;
        private const float LostMeters = 45f;
        // How far behind the leader someone who was lost shows up at the least.
        private const float CatchUpMeters = 20f;

        // Where the leader walked, in the world, with their height as Y. The oldest first.
        private readonly List<Vector3> ListFootstep;
        private double SecondsLeft;

        public CompanionWatch()
        {
            ListFootstep = new List<Vector3>();
        }

        public void Advance(NavMapGameManager Manager, double Seconds)
        {
            SecondsLeft -= Seconds;
            if (SecondsLeft > 0d || TownLife.Book == null || TownLife.Book.ListHire.Count == 0)
            {
                return;
            }

            SecondsLeft = SecondsBetween;
            List<PlayerCharacter> ListLeader = GuardRules.GetPlayerCharacters();
            if (ListLeader.Count == 0)
            {
                return;
            }

            PlayerCharacter Leader = ListLeader[0];
            Vector3 Corner = ChunkOrigin.Shift(Leader.SharedMapContex.CurrentMapInfo);
            Vector3 LeaderPlace = new Vector3(Leader.Position.X + Corner.X, Leader.Position.Z, Leader.Position.Y + Corner.Z);
            NoteFootstep(LeaderPlace);
            Vector3 CatchUpPlace;
            bool HasPlace = HasCatchUpPlace(LeaderPlace, out CatchUpPlace);
            foreach (CompanionHire ActiveHire in TownLife.Book.ListHire)
            {
                TownPerson Resident = TownLife.Book.Find(ActiveHire.PersonId);
                PlayerCharacter Companion = TownLife.FindBody(ActiveHire.PersonId);
                if (Resident.IsDead || (Companion != null && Companion.Combat.CombatEncounter != null))
                {
                    continue;
                }

                if (HasPlace && Vector2.Distance(TownLife.GetPlace(Resident), new Vector2(LeaderPlace.X, LeaderPlace.Z)) > LostMeters * PracticeMath.UnitsPerMeter)
                {
                    TownLife.PlaceResident(Manager, Resident, CatchUpPlace);
                    Companion = TownLife.FindBody(ActiveHire.PersonId);
                }

                if (Companion != null)
                {
                    Companions.Prepare(Companion, ActiveHire, Leader);
                }
            }
        }

        // The last footstep of the leader that is far enough behind.
        private bool HasCatchUpPlace(Vector3 LeaderPlace, out Vector3 CatchUpPlace)
        {
            for (int F = ListFootstep.Count - 1; F >= 0; F--)
            {
                if (Vector3.Distance(ListFootstep[F], LeaderPlace) >= CatchUpMeters * PracticeMath.UnitsPerMeter)
                {
                    CatchUpPlace = ListFootstep[F];
                    return true;
                }
            }

            CatchUpPlace = LeaderPlace;
            return false;
        }

        private void NoteFootstep(Vector3 LeaderPlace)
        {
            if (ListFootstep.Count > 0)
            {
                float Distance = Vector3.Distance(ListFootstep[ListFootstep.Count - 1], LeaderPlace);
                if (Distance < FootstepMeters * PracticeMath.UnitsPerMeter)
                {
                    return;
                }

                // Somewhere else at once, as through a gate: the way there can't be walked.
                if (Distance > LostMeters * PracticeMath.UnitsPerMeter)
                {
                    ListFootstep.Clear();
                }
            }

            ListFootstep.Add(LeaderPlace);
            if (ListFootstep.Count > FootstepCount)
            {
                ListFootstep.RemoveAt(0);
            }
        }
    }
}
