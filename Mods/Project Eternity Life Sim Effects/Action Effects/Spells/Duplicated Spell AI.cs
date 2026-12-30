namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which spell the computer duplicates: of those the duplicating spell lists for it, the one it expects the most from now.
    public static class DuplicatedSpellAI
    {
        public static CastableSpell GetBestDuplicateAI(LifeSimCharacterParams Params, CastableSpell DuplicatingSpell)
        {
            SpellDuplication Duplication = DuplicatingSpell.GetDuplication();
            AIActionPreview CapabilityPreview = Params.AIActionPreview;
            CastableSpell BestDuplicate = DuplicatingSpell;
            int BestWorth = 0;
            foreach (string SpellPath in Duplication.ListAISpellPath)
            {
                CastableSpell Duplicate = Duplication.CreateDuplicate(DuplicatingSpell, new Spell(SpellPath));
                if (Duplicate.GetCastChoices().Count > 0)
                {
                    Duplicate = Duplicate.CreateWithChoice(Duplicate.GetCastChoices()[0]);
                }

                Duplicate = SpellAimAI.CreateAimedAI(Params, Duplicate);
                AIActionPreview DuplicatePreview = new AIActionPreview();
                Params.AIActionPreview = DuplicatePreview;
                int ActionsSpent = Duplicate.CastSpell.MaxActions;
                SpellCastAIPreview.PreviewSpellCastAI(Params, Duplicate, new CastSpellManeuver(Duplicate, ActionsSpent), ActionsSpent);
                int Worth = DuplicatePreview.ExpectedHealing + DuplicatePreview.ExpectedDamage + DuplicatePreview.ExpectedDamageAvoided + DuplicatePreview.ExpectedAddedStrikeDamage;
                if (Worth > BestWorth)
                {
                    BestWorth = Worth;
                    BestDuplicate = Duplicate;
                }
            }

            Params.AIActionPreview = CapabilityPreview;
            return BestDuplicate;
        }
    }
}
