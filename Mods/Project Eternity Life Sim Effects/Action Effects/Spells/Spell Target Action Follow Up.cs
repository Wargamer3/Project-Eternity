using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reached uses an action of its own at once, for its reaction, as a double of it that strikes again.
    public sealed class SpellTargetActionFollowUp : SpellFollowUp
    {
        private readonly string ActionPath;
        // Only one that made a Strike on its last turn has something to repeat.
        private readonly bool NeedsEarlierStrike;

        public SpellTargetActionFollowUp(string ActionPath, bool NeedsEarlierStrike)
        {
            this.ActionPath = ActionPath;
            this.NeedsEarlierStrike = NeedsEarlierStrike;
        }

        // A blow of its weapon.
        public override int GetAIHelp(PlayerCharacter Friend)
        {
            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Friend);
            if (StrikeWeapon == null || !CanUse(Friend))
            {
                return 0;
            }

            return WeaponStrikeEstimate.GetAverageHitDamage(Friend, StrikeWeapon, 0);
        }

        private bool CanUse(PlayerCharacter Creature)
        {
            return Creature.CurrentHP > 0 && Creature.Combat.ReactionLeft > 0 && (!NeedsEarlierStrike || HasStruck(Creature));
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (!CanUse(ReachedCreature))
                {
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(ReachedCreature).AddText(" has nothing to repeat, or no reaction left."));
                    continue;
                }

                ReachedCreature.Combat.ReactionLeft--;
                ListSequence.Add(new EncounterTargetAction(Fight, ReachedCreature, ActionPath));
            }

            return new EncounterOrderedSequences(ListSequence);
        }

        private static bool HasStruck(PlayerCharacter Creature)
        {
            foreach (NamedAction UsedAction in Creature.Combat.ListTurnAction)
            {
                if (UsedAction.Kind == NamedAction.Kinds.Strike)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
