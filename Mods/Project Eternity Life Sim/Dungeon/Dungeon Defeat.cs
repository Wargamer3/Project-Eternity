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
                    PlayerCharacter Character = ActiveMember.Body;
                    LeaveDungeon(ActiveMember.Id);
                    Character.Combat.Dead = false;
                    FightRoll.RecoverFromDying(Character);
                    Character.Combat.DyingValue = 0;
                    Character.Combat.DyingRecoveryRemaining = 0d;
                    Character.Combat.KnockedOut = false;
                    Character.CurrentHP = 1;
                    Character.Combat.TempHP = 0;
                    Character.Combat.Persistent.Clear();
                    Character.Combat.PersistentDamageRemaining = 0d;
                    Character.SwingRemaining = 0d;
                    Character.Combat.Grabbed = false;
                    Character.Combat.Prone = false;
                    Character.Orders.RecoverFromIncapacitation();
                    Character.Logs.AddLog("Party defeated. Rescued to the surface at 1 HP; equipment, loot and spent spell slots are unchanged.");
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
