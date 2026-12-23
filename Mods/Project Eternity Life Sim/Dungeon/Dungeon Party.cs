using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class PartyMember
    {
        public string Id;
        public string Name;
        public int Seat = -1;
        public bool InParty;
        public bool Resident;
        public LifeSkill Trade;
        public string Tool;
        public PlayerCharacter Body;
    }

    public enum JoinKind { PickNew, TakeExisting, Wait, Ready, }

    public class DungeonParty
    {
        public const int Cap = 4;

        public bool Started;
        public readonly List<PartyMember> Roster;

        public DungeonParty()
        {
            Roster = new List<PartyMember>();
        }


        public int PartyCount()
        {
            int Count = 0;
            for (int R = 0; R < Roster.Count; R++)
            {
                if (Roster[R].InParty)
                {
                    Count++;
                }
            }

            return Count;
        }

        public int Uncontrolled()
        {
            int Count = 0;
            for (int R = 0; R < Roster.Count; R++)
            {
                if (Roster[R].Seat < 0)
                {
                    Count++;
                }
            }

            return Count;
        }

        public PartyMember Lead()
        {
            for (int R = 0; R < Roster.Count; R++)
            {
                if (Roster[R].InParty)
                {
                    return Roster[R];
                }
            }

            return null;
        }

        // The body of the party loaded from the save. Null when it hasn't joined.
        public PlayerCharacter GetSavedCharacter(Guid CharacterSaveId)
        {
            foreach (PartyMember ActiveMember in Roster)
            {
                if (ActiveMember.Body != null && ActiveMember.Body.CharacterSaveId == CharacterSaveId)
                {
                    return ActiveMember.Body;
                }
            }

            return null;
        }

        public PartyMember Find(string Id)
        {
            for (int R = 0; R < Roster.Count; R++)
            {
                if (Roster[R].Id == Id)
                {
                    return Roster[R];
                }
            }

            return null;
        }

        public PartyMember BySeat(int Seat)
        {
            for (int R = 0; R < Roster.Count; R++)
            {
                if (Roster[R].Seat == Seat)
                {
                    return Roster[R];
                }
            }

            return null;
        }

        public static JoinKind Kind(bool Started, bool Seated, int Uncontrolled)
        {
            if (Seated)
            {
                return JoinKind.Ready;
            }

            if (!Started)
            {
                return JoinKind.PickNew;
            }

            if (Uncontrolled > 0)
            {
                return JoinKind.TakeExisting;
            }

            return JoinKind.Wait;
        }

        public void Note(int SeatsPresent)
        {
            int Picked = 0;
            for (int R = 0; R < Roster.Count; R++)
            {
                if (Roster[R].Seat >= 0)
                {
                    Picked++;
                }
            }

            if (!Started && Picked >= SeatsPresent && Picked > 0)
            {
                Started = true;
            }
        }

        public PartyMember Pick(int Seat, string Id, string Name)
        {
            if (Started || string.IsNullOrEmpty(Id) || BySeat(Seat) != null || Find(Id) != null || PartyCount() >= Cap)
            {
                return null;
            }

            PartyMember Who = new PartyMember();
            Who.Id = Id;
            if (string.IsNullOrEmpty(Name))
            {
                Who.Name = Id;
            }
            else
            {
                Who.Name = Name;
            }
            Who.Seat = Seat;
            Who.InParty = true;
            Roster.Add(Who);
            return Who;
        }

        public bool LateJoin(int Seat, string Id)
        {
            if (!Started || BySeat(Seat) != null)
            {
                return false;
            }

            PartyMember Who = Find(Id);
            if (Who == null || Who.Seat >= 0)
            {
                return false;
            }

            Who.Seat = Seat;
            return true;
        }

        public PartyMember Leave(int Seat)
        {
            PartyMember Who = BySeat(Seat);
            if (Who == null)
            {
                return null;
            }

            Who.Seat = -1;
            return Who;
        }

        public bool Recruit(string Id, string Name, out bool SentHome)
        {
            return Recruit(Id, Name, LifeSkill.None, out SentHome);
        }

        public bool Recruit(string Id, string Name, LifeSkill Trade, out bool SentHome)
        {
            SentHome = false;
            if (string.IsNullOrEmpty(Id) || Find(Id) != null)
            {
                return false;
            }

            PartyMember Who = new PartyMember();
            Who.Id = Id;
            if (string.IsNullOrEmpty(Name))
            {
                Who.Name = Id;
            }
            else
            {
                Who.Name = Name;
            }
            Who.Resident = true;
            Who.Trade = Trade;
            Who.Tool = Trades.Starter(Trade);
            if (PartyCount() < Cap)
            {
                Who.InParty = true;
                Roster.Add(Who);
                return true;
            }

            SentHome = true;
            Who.InParty = false;
            Roster.Add(Who);
            return false;
        }

        public bool InviteHome(string Id, string Name)
        {
            if (string.IsNullOrEmpty(Id))
            {
                return false;
            }

            PartyMember Who = Find(Id);
            if (Who == null)
            {
                Who = new PartyMember();
                Who.Id = Id;
                if (string.IsNullOrEmpty(Name))
                {
                    Who.Name = Id;
                }
                else
                {
                    Who.Name = Name;
                }
                Roster.Add(Who);
            }

            Who.Resident = true;
            return true;
        }
    }

}
