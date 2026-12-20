using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell one creature saves against: once the save has its result, the creatures of the fight are asked about the damage it would deal, then its damage
    /// and conditions are applied, and what the reactions do afterwards follows.
    /// </summary>
    public sealed class EncounterSpellSave : EncounterSequence
    {
        public enum Stages { WaitForSave, OfferDamageReactions, PlayFollowUps }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter SpellUser;
        private readonly PlayerCharacter Target;
        // What the log says first: the spell user casting the spell, or the spell reaching the creature again.
        private readonly CombatLogLine OpeningLine;
        private readonly StrikeRoll Roll;
        private readonly DefensiveSave SpellSave;
        private readonly DamageReactions Reactions;
        private Stages Stage;
        private Dictionary<string, int> DicSavedDamage;
        private EncounterDamageReactionOffer DamageReactionOffer;
        private int NextFollowUpIndex;

        public EncounterSpellSave(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target, CombatLogLine OpeningLine, StrikeRoll Roll, DefensiveSave SpellSave)
        {
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.Target = Target;
            this.OpeningLine = OpeningLine;
            this.Roll = Roll;
            this.SpellSave = SpellSave;
            Reactions = new DamageReactions();
            Stage = Stages.WaitForSave;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.WaitForSave)
            {
                if (!SpellSave.HasResult())
                {
                    return;
                }

                DicSavedDamage = Fight.Spells.GetSavedDamageByType(Target, Roll, SpellSave.GetResult(), Fight.Spells.RollSpellSaveDamage(Roll));
                List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
                ListTarget.Add(Target);
                DamageReactionOffer = new EncounterDamageReactionOffer(Fight, SpellUser, ListTarget, DicSavedDamage, Roll, Roll.Save + " save", Reactions);
                Stage = Stages.OfferDamageReactions;
            }

            if (Stage == Stages.OfferDamageReactions)
            {
                DamageReactionOffer.PlayStages();
                if (!DamageReactionOffer.IsComplete)
                {
                    return;
                }

                Fight.Report(OpeningLine);
                Fight.LastDamage = Fight.Spells.ApplySpellSave(SpellUser, Target, Roll, SpellSave.GetResult(), DicSavedDamage, Reactions);
                Stage = Stages.PlayFollowUps;
            }

            while (NextFollowUpIndex < Reactions.ListFollowUpSequence.Count)
            {
                EncounterSequence FollowUpSequence = Reactions.ListFollowUpSequence[NextFollowUpIndex];
                FollowUpSequence.PlayStages();
                if (!FollowUpSequence.IsComplete)
                {
                    return;
                }

                NextFollowUpIndex++;
            }

            IsComplete = true;
        }
    }
}
