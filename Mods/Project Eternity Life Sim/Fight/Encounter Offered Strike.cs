using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A melee Strike a creature can make with its reaction against one of the creatures in its reach, as an ally thrown beside a foe. Its player chooses the target or
    /// declines; the AI strikes. Nothing is asked of a creature without a reaction or without a target.
    /// </summary>
    public sealed class EncounterOfferedStrike : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Striker;
        private readonly string Prompt;
        private readonly List<PlayerCharacter> ListFoe;
        private SpellTargetChoice FoeChoice;
        private EncounterReactionStrike OfferedStrike;

        // ListFoe: the creatures it can choose among. Those it can't Strike are left out.
        public EncounterOfferedStrike(OverworldEncounter Encounter, PlayerCharacter Striker, string Prompt, List<PlayerCharacter> ListFoe)
        {
            this.Encounter = Encounter;
            this.Striker = Striker;
            this.Prompt = Prompt;
            this.ListFoe = ListFoe;
        }

        public override void PlayStages()
        {
            if (OfferedStrike != null)
            {
                IsComplete = OfferedStrike.IsComplete;
                return;
            }

            if (FoeChoice == null)
            {
                List<PlayerCharacter> ListTarget = GetTargets();
                if (ListTarget.Count == 0 || !Encounter.Fight.HasReaction(Striker, Prompt) || Striker.Combat.PreventsActions())
                {
                    IsComplete = true;
                    return;
                }

                FoeChoice = Encounter.Fight.AskTarget(new SpellTargetChoice(Striker, Prompt, ListTarget));
            }

            if (!FoeChoice.Answered)
            {
                return;
            }

            if (FoeChoice.ChosenTarget != null && Encounter.Fight.SpendReaction(Striker, Prompt))
            {
                OfferedStrike = Encounter.Fight.Strikes.StartReactionStrike(Striker, FoeChoice.ChosenTarget, MeleeReach.GetReactionWeapon(Striker, FoeChoice.ChosenTarget),
                    RandomHelper.Next(20) + 1, "Strike", 0, false);
            }

            IsComplete = OfferedStrike == null || OfferedStrike.IsComplete;
        }

        private List<PlayerCharacter> GetTargets()
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter Foe in ListFoe)
            {
                if (Foe != Striker && MeleeReach.GetReactionWeapon(Striker, Foe) != null)
                {
                    ListTarget.Add(Foe);
                }
            }

            return ListTarget;
        }
    }
}
