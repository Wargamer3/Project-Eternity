using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The actions a minion can take on its master's turn without being commanded, such as the one action of a mature animal companion.
    // Restricted actions can only Strike, move, or use a capability with one of the listed traits. The traits of the minion give them again on each reading.
    public class UncommandedActions
    {
        public int Actions;
        public bool IsRestricted;
        public bool AllowsStrike;
        public bool AllowsMovement;
        public readonly List<string> ListCapabilityTraitPath;

        public UncommandedActions()
        {
            ListCapabilityTraitPath = new List<string>();
            Clear();
        }

        public void Clear()
        {
            Actions = 0;
            IsRestricted = true;
            AllowsStrike = false;
            AllowsMovement = false;
            ListCapabilityTraitPath.Clear();
        }

        // Several grants add up to what the most generous one allows.
        public void Grant(int GrantedActions, bool RestrictsActions, bool GrantsStrike, bool GrantsMovement, IEnumerable<string> ListGrantedTraitPath)
        {
            Actions = Math.Max(Actions, GrantedActions);
            IsRestricted &= RestrictsActions;
            AllowsStrike |= GrantsStrike;
            AllowsMovement |= GrantsMovement;
            foreach (string GrantedTraitPath in ListGrantedTraitPath)
            {
                if (!ListCapabilityTraitPath.Contains(GrantedTraitPath))
                {
                    ListCapabilityTraitPath.Add(GrantedTraitPath);
                }
            }
        }

        public void CopyFrom(UncommandedActions Source)
        {
            Clear();
            Grant(Source.Actions, Source.IsRestricted, Source.AllowsStrike, Source.AllowsMovement, Source.ListCapabilityTraitPath);
        }

        public bool AllowsStrikeAction()
        {
            return !IsRestricted || AllowsStrike;
        }

        public bool AllowsMoveAction()
        {
            return !IsRestricted || AllowsMovement;
        }

        public bool AllowsCapability(CharacterCapability Capability)
        {
            if (!IsRestricted)
            {
                return true;
            }

            foreach (string AllowedTraitPath in ListCapabilityTraitPath)
            {
                if (Capability.HasTraitAsset(AllowedTraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        // Raising a shield, reloading, leaving a stance and other actions that are neither Strikes, moves nor capabilities.
        public bool AllowsOtherAction()
        {
            return !IsRestricted;
        }
    }
}
