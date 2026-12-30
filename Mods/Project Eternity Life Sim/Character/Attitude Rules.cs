using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attitude of a person toward another one: what their town and their groups think of the household, moved by their own bond and by what they were told lately.
    public static class AttitudeRules
    {
        public const double WeekHours = 168d;

        private static readonly List<Attitudes> ListAttitude = new List<Attitudes>()
        {
            Attitudes.Hostile, Attitudes.Unfriendly, Attitudes.Indifferent, Attitudes.Friendly, Attitudes.Helpful,
        };

        public static Attitudes GetAttitude(PlayerCharacter Person, PlayerCharacter Other)
        {
            if (Other.Disguise.Hides(Person))
            {
                return Other.Disguise.GetAttitude(Person);
            }

            CharacterRelationship Bond = Person.RelationshipWith(Other);
            if (Bond.Status == RelationshipStatus.Hated)
            {
                return Attitudes.Hostile;
            }

            int Steps = GetBondSteps(Bond) + Bond.GetAttitudeShift(Person.SimHour);
            if (IsOfHousehold(Other) && !IsOfHousehold(Person))
            {
                Steps += GetGroupSteps(Person);
            }

            return GetAttitudeAt(ListAttitude.IndexOf(Attitudes.Indifferent) + Steps);
        }

        // Makes the attitude better or worse by some steps for some hours.
        public static void MoveAttitude(PlayerCharacter Person, PlayerCharacter Other, int Steps, double Hours)
        {
            SetAttitude(Person, Other, GetAttitudeAt(ListAttitude.IndexOf(GetAttitude(Person, Other)) + Steps), Hours);
        }

        // Someone who was hated before what they were told stays so.
        public static void SetAttitude(PlayerCharacter Person, PlayerCharacter Other, Attitudes NewAttitude, double Hours)
        {
            if (Other.Disguise.Hides(Person))
            {
                Other.Disguise.SetAttitude(Person, NewAttitude);
                return;
            }

            CharacterRelationship Bond = Person.RelationshipWith(Other);
            int AddedSteps = ListAttitude.IndexOf(NewAttitude) - ListAttitude.IndexOf(GetAttitude(Person, Other));
            Bond.SetAttitudeShift(Bond.GetAttitudeShift(Person.SimHour) + AddedSteps, Person.SimHour + Hours);
        }

        // The characters the players lead and those who live with them share what the towns think of them.
        public static bool IsOfHousehold(PlayerCharacter Person)
        {
            if (TownLife.Game == null)
            {
                return false;
            }

            foreach (PartyMember Member in TownLife.Game.Home.Party.Roster)
            {
                if (Member.Body == Person)
                {
                    return true;
                }
            }

            foreach (PlayerOverseer LocalPlayer in TownLife.Game.ListLocalPlayer)
            {
                if (LocalPlayer.ListControlledCharacter.Contains(Person))
                {
                    return true;
                }
            }

            return false;
        }

        // Those of the household who are in the world now.
        public static List<PlayerCharacter> GetHousehold()
        {
            if (TownLife.Game == null)
            {
                return new List<PlayerCharacter>();
            }

            List<PlayerCharacter> ListMember = GuardRules.GetPlayerCharacters();
            foreach (PartyMember Member in TownLife.Game.Home.Party.Roster)
            {
                if (Member.Body != null && Member.Body.SharedMapContex.CurrentMapInfo != null && !ListMember.Contains(Member.Body))
                {
                    ListMember.Add(Member.Body);
                }
            }

            return ListMember;
        }

        // As it is written after the name of the person.
        public static string GetName(Attitudes Attitude)
        {
            return Attitude.ToString().ToLowerInvariant();
        }

        private static Attitudes GetAttitudeAt(int Index)
        {
            return ListAttitude[Math.Clamp(Index, 0, ListAttitude.Count - 1)];
        }

        private static int GetBondSteps(CharacterRelationship Bond)
        {
            int Steps = 0;
            if (Bond.Status == RelationshipStatus.Friendly)
            {
                Steps = 1;
            }
            else if (Bond.Status != RelationshipStatus.Neutral)
            {
                Steps = 2;
            }

            if (Bond.Mood == RelationshipMood.Angry)
            {
                Steps--;
            }

            return Steps;
        }

        // Of the town and the groups someone belongs to, the one with the strongest opinion counts.
        private static int GetGroupSteps(PlayerCharacter Person)
        {
            TownPerson Resident = WorkSchedule.GetPerson(Person);
            if (Resident == null)
            {
                return 0;
            }

            ReputationScore StrongestScore = null;
            if (Resident.Town >= 0 && Resident.Town < TownLife.Book.Towns.Count)
            {
                StrongestScore = TownLife.Book.Towns[Resident.Town].Reputation;
            }

            foreach (ReputationGroup ActiveGroup in TownLife.Book.Reputations.ListGroup)
            {
                if (ActiveGroup.ListMemberId.Contains(Resident.Id) && (StrongestScore == null || Math.Abs(ActiveGroup.Score.Points) > Math.Abs(StrongestScore.Points)))
                {
                    StrongestScore = ActiveGroup.Score;
                }
            }

            if (StrongestScore == null)
            {
                return 0;
            }

            return ReputationTable.GetTier(StrongestScore.Points).AttitudeSteps;
        }
    }
}
