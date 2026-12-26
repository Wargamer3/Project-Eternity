using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The characters of its group a player can drive in an action fight: those on their feet that no other player drives.
    public static class ActionParty
    {
        // The next one after the character driven now, in the order of the group, or the one before it with a Direction of -1. Null when there is no other.
        public static PlayerCharacter GetNextFighter(PlayerOverseer Player, OverworldEncounter Encounter, PlayerCharacter DrivenCharacter, int Direction)
        {
            List<PlayerCharacter> ListMember = Player.Session.Assigned;
            int MemberIndex = ListMember.IndexOf(DrivenCharacter);
            for (int M = 0; M < ListMember.Count; M++)
            {
                MemberIndex = (MemberIndex + Direction + ListMember.Count) % ListMember.Count;
                PlayerCharacter Member = ListMember[MemberIndex];
                if (Member != DrivenCharacter && CanDrive(Player, Encounter, Member))
                {
                    return Member;
                }
            }

            return null;
        }

        private static bool CanDrive(PlayerOverseer Player, OverworldEncounter Encounter, PlayerCharacter Member)
        {
            if (Member.CurrentHP <= 0 || Member.Combat.HiddenFromBattle || Member.Combat.Owner != null || !Encounter.Fight.Bodies.Contains(Member))
            {
                return false;
            }

            return Member.SharedMapContex.User == null || Member.SharedMapContex.User == Player;
        }
    }
}
