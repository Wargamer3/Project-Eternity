using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Going into a dungeon built in the world, with everyone who comes along.
    public static class DungeonVisit
    {
        // The player's other characters come along from this far.
        const float GatherFeet = 60f;

        // Leaves the dungeon the party may be in, and brings the player's group to the floor, at the stairs up.
        public static void Start(NavMapGameManager Manager, PlaySession Session, DungeonRun Run, DungeonFloor Floor)
        {
            PlayerCharacter Visitor = Run.Party.Find(Session.PartyId).Body;
            DungeonRun LeftRun = Manager.Home.RunFor(Session);
            if (LeftRun.FloorOf.ContainsKey(Session.PartyId))
            {
                LeftRun.LeaveWithParty(Session.PartyId);
            }

            DungeonGroup LeftGroup = WorldStream.DungeonPlaces.GetGroupOf(Visitor);
            if (LeftGroup != null)
            {
                LeftGroup.GoOutside();
            }

            DungeonGroup Group = new DungeonGroup(Manager, Session, Run);
            Group.Join(Visitor);
            foreach (PartyMember InvitedMember in Run.Party.Roster)
            {
                if (InvitedMember.InParty && InvitedMember.Seat < 0 && !InvitedMember.Resident && InvitedMember.Body != null && CanCome(Manager, Session, Group, InvitedMember.Body))
                {
                    Group.Join(InvitedMember.Body);
                }
            }

            Vector3 VisitorPoint = ArenaGround.GetWorldPosition(Visitor);
            foreach (PlayerCharacter OwnCharacter in Session.Assigned)
            {
                if (CanCome(Manager, Session, Group, OwnCharacter) && Vector3.Distance(ArenaGround.GetWorldPosition(OwnCharacter), VisitorPoint) <= PracticeMath.ToUnits(GatherFeet))
                {
                    Group.Join(OwnCharacter);
                }
            }

            WorldStream.DungeonPlaces.AddGroup(Group);
            Group.EnterFloor(Floor, Floor.At(Floor.UpX, Floor.UpY));
        }

        // Someone who is in the world, free to go, and not played by another player.
        static bool CanCome(NavMapGameManager Manager, PlaySession Session, DungeonGroup Group, PlayerCharacter Body)
        {
            if (Group.Contains(Body) || Body.Movement.ResidentChunk == null || Body.Life.Away.Busy || Body.Combat.Incapacitated || Body.Combat.CombatEncounter != null)
            {
                return false;
            }

            foreach (PlayerOverseer LocalPlayer in Manager.ListLocalPlayer)
            {
                if (LocalPlayer.Session != Session && LocalPlayer.Session.InformationCharacter == Body)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
