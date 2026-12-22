using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A copy of a spell another creature cast, which a reaction gives its user to cast once until the end of its next turn: the reaction's own lasting spell grants
    // the copied spell and the capability that casts it, found by the spell's name in the folder of spell capabilities.
    public static class TriggeringSpellGrant
    {
        // True when the spell has a capability that casts it, which the copy offers.
        public static bool HasCapability(Spell CopiedSpell)
        {
            foreach (Unlockable SpellUnlockable in CopiedSpell.ListUnlockable)
            {
                if (SpellUnlockable.ItemToUnlock.UnlcokableTypeName == UnlockableEncounterCapability.UnlockableTypeName)
                {
                    return true;
                }
            }

            return false;
        }

        // GrantedRank: the rank the copy is cast at, 0 for the granting spell's. SpendsSlot: casting it spends a spell slot of that rank.
        public static void Grant(PlayerCharacter Reactor, ActiveSpell GrantingSpell, Spell CopiedSpell, string CapabilityFolder, int GrantedRank, bool SpendsSlot)
        {
            string SpellName = CopiedSpell.RelativePath.Substring(CopiedSpell.RelativePath.LastIndexOf('/') + 1);
            GrantingSpell.GrantedSpellPath = CopiedSpell.RelativePath;
            GrantingSpell.GrantedCapabilityPath = CapabilityFolder + "/" + SpellName;
            GrantingSpell.GrantedSpellRank = GrantedRank;
            GrantingSpell.GrantedSpellSpendsSlot = SpendsSlot;
            GrantingSpell.EndsWhenGrantedSpellCast = true;
            // Until the end of the reactor's next turn: a round goes at the start of its turn, and the spell ends at the end of that turn.
            GrantingSpell.RoundsLeft = 2;
            GrantingSpell.EndsAtTurnEnd = true;
            GrantingSpell.ListAffected.Add(Reactor);
            Reactor.ActiveSpells.Add(GrantingSpell);
        }
    }
}
