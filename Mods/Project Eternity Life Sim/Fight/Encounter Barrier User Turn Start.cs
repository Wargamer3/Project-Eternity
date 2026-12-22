using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The start of the turn of a spell user whose barriers act then, as the limbs of a bulwark of bones: for each such spell, the spell user chooses a creature it is
    /// aware of in a zone along the standing sections of the barrier, or none, and the spell acts on it (the Barrier User Turn Start moment). An attack the barrier
    /// makes ignores the cover the barrier itself gives.
    /// </summary>
    public sealed class EncounterBarrierUserTurnStart : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter SpellUser;
        private readonly List<ActiveSpell> ListActingSpell;
        private int NextSpellIndex;
        private ActiveSpell ChoosingSpell;
        // The spell user's choice for the spell being played. Null when none is asked.
        private SpellTargetChoice PendingChoice;

        public EncounterBarrierUserTurnStart(Skirmish Fight, PlayerCharacter SpellUser, List<ActiveSpell> ListActingSpell)
        {
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.ListActingSpell = ListActingSpell;
        }

        public override void PlayStages()
        {
            while (true)
            {
                if (PendingChoice != null)
                {
                    if (!PendingChoice.Answered)
                    {
                        return;
                    }

                    // The spell may have ended while its user chose, as when its barrier fell.
                    if (PendingChoice.ChosenTarget != null && ChoosingSpell.ListBarrier.Count > 0 && ChoosingSpell.ListBarrier[0].HasStandingSection())
                    {
                        ChoosingSpell.SourceCastableSpell.ApplyMoment(Fight, ChoosingSpell, PendingChoice.ChosenTarget, LifeSimRequirement.BarrierUserTurnStartRequirementName, true,
                            ChoosingSpell.ListBarrier[0]);
                    }

                    PendingChoice = null;
                }

                if (NextSpellIndex >= ListActingSpell.Count)
                {
                    IsComplete = true;
                    return;
                }

                ChoosingSpell = ListActingSpell[NextSpellIndex];
                NextSpellIndex++;
                List<PlayerCharacter> ListTarget = GetCreaturesInZones(ChoosingSpell);
                if (ListTarget.Count > 0)
                {
                    PendingChoice = Fight.AskSpellTarget(SpellUser, "Your turn starts:", ChoosingSpell.SourceCastableSpell, ListTarget, true);
                }
            }
        }

        // The living creatures the spell user is aware of standing in a zone along the standing sections of the spell's barrier, the nearest to the spell user first.
        private List<PlayerCharacter> GetCreaturesInZones(ActiveSpell ActingSpell)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == SpellUser || Combatant.CurrentHP <= 0 || !EncounterAwareness.CanTarget(Fight, SpellUser, Combatant) || !IsInStandingZone(ActingSpell, Combatant))
                {
                    continue;
                }

                int Index = 0;
                while (Index < ListTarget.Count && CombatFrame.Distance(SpellUser, ListTarget[Index]) <= CombatFrame.Distance(SpellUser, Combatant))
                {
                    Index++;
                }

                ListTarget.Insert(Index, Combatant);
            }

            return ListTarget;
        }

        private bool IsInStandingZone(ActiveSpell ActingSpell, PlayerCharacter Combatant)
        {
            foreach (SpellZone OwnZone in ActingSpell.ListZone)
            {
                if (OwnZone.AlongBarrier == SpellZone.BarrierParts.Standing && OwnZone.Contains(Fight, Combatant))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
