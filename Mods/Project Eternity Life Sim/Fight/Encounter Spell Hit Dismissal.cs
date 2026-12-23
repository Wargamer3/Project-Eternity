namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // After a hit, the user of a spell chooses whether to Dismiss it as a free action to act on the creature it hit, as flames that leave a staff to burn that creature.
    public sealed class EncounterSpellHitDismissal : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly ActiveSpell HitSpell;
        private readonly PlayerCharacter StruckCreature;
        private EncounterDecision DismissalDecision;

        public EncounterSpellHitDismissal(Skirmish Fight, ActiveSpell HitSpell, PlayerCharacter StruckCreature)
        {
            this.Fight = Fight;
            this.HitSpell = HitSpell;
            this.StruckCreature = StruckCreature;
        }

        public override void PlayStages()
        {
            if (DismissalDecision == null)
            {
                if (StruckCreature.CurrentHP <= 0 || !HitSpell.SpellUser.ActiveSpells.IsLasting(HitSpell))
                {
                    IsComplete = true;
                    return;
                }

                string Prompt = "Dismiss " + HitSpell.CastSpell.Name + " on " + StruckCreature.Name + "?";
                DismissalDecision = Fight.AskCombatDecision(HitSpell.SpellUser, Prompt, "Dismiss", "Keep the spell");
            }

            if (!DismissalDecision.Answered)
            {
                return;
            }

            if (DismissalDecision.Accepted)
            {
                HitSpell.SourceCastableSpell.ApplyMoment(Fight, HitSpell, StruckCreature, LifeSimRequirement.SpellDismissedOnHitRequirementName, false);
                HitSpell.SpellUser.ActiveSpells.EndSpell(HitSpell);
            }

            IsComplete = true;
        }
    }
}
