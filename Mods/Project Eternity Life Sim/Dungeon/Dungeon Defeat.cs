using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class DungeonRun
    {
        readonly HashSet<string> RescuedMembers;

        internal void RescueDefeatedParties()
        {
            PartyMember Leader = Party.Lead();
            List<PartyMember> ListGroup = new List<PartyMember>();
            foreach (PartyMember ActiveRoot in Party.Roster)
            {
                if (ActiveRoot != Leader && ActiveRoot.Seat < 0)
                {
                    continue;
                }
        
                ListGroup.Clear();
                bool AllDown = true;
                foreach (PartyMember ActiveMember in Party.Roster)
                {
                    if (!ActiveMember.InParty || !FloorOf.ContainsKey(ActiveMember.Id) || !(ActiveMember == ActiveRoot || ActiveRoot == Leader && ActiveMember.Seat < 0))
                    {
                        continue;
                    }
        
                    if (ActiveMember.Body == null)
                    {
                        throw new InvalidOperationException("Dungeon rescue requires a body for party member '" + ActiveMember.Id + "'.");
                    }
        
                    ListGroup.Add(ActiveMember);
                    AllDown &= ActiveMember.Body.Combat.Incapacitated;
                }
        
        
                if (!AllDown || ListGroup.Count == 0)
                {
                    continue;
                }
        
                foreach (PartyMember ActiveMember in ListGroup)
                {
                    if (ActiveMember.Body.MaxHP <= 0)
                    {
                        throw new InvalidOperationException("Dungeon rescue requires positive maximum HP for '" + ActiveMember.Id + "'.");
                    }
                }
        
                foreach (PartyMember ActiveMember in ListGroup)
                {
                    LeaveDungeon(ActiveMember.Id);
                    DungeonRecovery.Recover(ActiveMember.Body);
                    RescuedMembers.Add(ActiveMember.Id);
                }
            }
        }

        internal bool TakeRescueNotice(string Id)
        {
            return RescuedMembers.Remove(Id);
        }
    }
}
