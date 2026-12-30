using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A saving throw, played one stage at a time: the creatures of the fight are asked about it before it is rolled (Before Save), it is rolled, twice keeping the
    /// better when a reaction gives it that fortune, the defender may reroll it (DefensiveRollChoice), then the creatures are asked about its result (Save Result).
    /// Once its result is known, the predictions made about it take effect. Skirmish.RollDefensiveSave starts it; HasResult says when its result can be read.
    /// A spell counteracted before the roll isn't saved against: IsNegated says so.
    /// </summary>
    public sealed class DefensiveSave : EncounterSequence
    {
        public enum Stages { OfferBeforeSave, RollSave, WaitForReroll, OfferSaveResult }

        // The roll a save made again keeps (RollAgain).
        public enum KeptRolls : byte { New, Better, Worse }

        public readonly SaveEffect Effect;
        public readonly PlayerCharacter Defender;
        public readonly string Save;
        public readonly int DC;
        private readonly Skirmish Fight;
        private readonly int Bonus;
        private readonly int Penalty;
        private readonly int EffectStatusBonus;
        // The natural roll the result is read from: a fortune or the defender's reroll replaces it.
        private int Natural;
        private Stages Stage;
        private EncounterSaveReactionOffer ReactionOffer;
        private DefensiveRollChoice RerollChoice;
        // The result of a save that isn't rolled, as a willing creature that fails, or the one a finished save keeps. Read only when HasFixedResult.
        private bool HasFixedResult;
        private SavingThrowResult FixedResult;
        // What the defender saves against doesn't affect it anymore, as one whose trapped mind struck back at the source.
        public bool IsSpared;
        // The status bonus a spell that nudges fate gives the failed save, 0 for none.
        private int NudgeBonus;
        // The circumstance bonus the defender's reroll gives the save, 0 for none.
        private int RerollBonus;
        // The status bonus the defender's reroll gives the save, 0 for none.
        private int RerollStatusBonus;
        // A spell gave the defender a fortune on this save.
        private bool UsesSpellFortune;
        // The save had its fortune or its misfortune: no other one changes it.
        private bool IsFateSettled;
        // The circumstance bonus of a reaction that disrupted a misfortune on the save, 0 for none.
        private int FateBonus;
        // The save critically fails whatever its roll, as a lucky number that came up twice (SpellReroll).
        private bool FailsCritically;

        public DefensiveSave(Skirmish Fight, SaveEffect Effect, PlayerCharacter Defender, string Save, int Natural, int Bonus, int Penalty, int DC, int EffectStatusBonus)
        {
            this.Fight = Fight;
            this.Effect = Effect;
            this.Defender = Defender;
            this.Save = Save;
            this.Natural = Natural;
            this.Bonus = Bonus;
            this.Penalty = Penalty;
            this.DC = DC;
            this.EffectStatusBonus = EffectStatusBonus;
            Stage = Stages.OfferBeforeSave;
        }

        // A save with its result already known, without a roll.
        public DefensiveSave(SaveEffect Effect, PlayerCharacter Defender, string Save, int DC, SavingThrowResult FixedResult)
        {
            this.Effect = Effect;
            this.Defender = Defender;
            this.Save = Save;
            this.DC = DC;
            this.FixedResult = FixedResult;
            HasFixedResult = true;
            IsComplete = true;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferBeforeSave)
            {
                if (ReactionOffer == null)
                {
                    ReactionOffer = new EncounterSaveReactionOffer(Fight, this, EncounterSaveReactionOffer.SaveMoments.BeforeSave);
                }

                ReactionOffer.PlayStages();
                if (!ReactionOffer.IsComplete)
                {
                    return;
                }

                ReactionOffer = null;
                Stage = Stages.RollSave;
            }

            if (Stage == Stages.RollSave)
            {
                if (IsNegated())
                {
                    IsComplete = true;
                    return;
                }

                RollWithFortune();
                RerollNumber();
                Natural = Defender.ActiveSpells.LimitNatural(Save, Natural);
                PlayerCharacter Lender = Effect.Reactions.GetModifierLender(Defender, Save, GetOwnModifier());
                if (Lender != null)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Defender).AddText(" uses ").AddCombatant(Lender).AddText("'s ").AddAction(Save).AddText(" modifier."));
                }

                RerollChoice = Fight.AskSaveReroll(this, GetResult(Natural).Degree, Natural);
                if (RerollChoice == null && !UsesFortune() && GetResult(Natural).Degree < StrikeDegree.Success && Effect.Reactions.SharesReroll(Fight, Defender))
                {
                    RollAgain(KeptRolls.Better);
                }

                Stage = Stages.WaitForReroll;
            }

            if (Stage == Stages.WaitForReroll)
            {
                if (RerollChoice != null)
                {
                    if (!RerollChoice.Completed)
                    {
                        return;
                    }

                    Natural = RerollChoice.SelectedNatural;
                    RerollBonus = RerollChoice.CircumstanceBonus;
                    RerollStatusBonus = RerollChoice.StatusBonus;
                    IsFateSettled = IsFateSettled || RerollChoice.IsRerolled;
                    RerollChoice = null;
                }

                NudgeSave();
                ReactionOffer = new EncounterSaveReactionOffer(Fight, this, EncounterSaveReactionOffer.SaveMoments.SaveResult);
                Stage = Stages.OfferSaveResult;
            }

            ReactionOffer.PlayStages();
            if (!ReactionOffer.IsComplete)
            {
                return;
            }

            ReduceEffectDamage();
            ApplyPredictions();
            KeepResult();
            IsComplete = true;
        }

        // A failed save gains the bonus of a spell that nudges fate when it improves its degree, which ends the spell.
        private void NudgeSave()
        {
            StrikeDegree RolledDegree = GetResult().Degree;
            if (RolledDegree >= StrikeDegree.Success)
            {
                return;
            }

            NudgeBonus = Defender.ActiveSpells.GetRollNudge(Save);
            if (NudgeBonus > 0 && GetResult().Degree > RolledDegree)
            {
                Defender.ActiveSpells.SpendRollNudge(Save);
            }
            else
            {
                NudgeBonus = 0;
            }
        }

        // The spells that lasted until this save end: its result stays the one it had with their bonuses.
        private void KeepResult()
        {
            FixedResult = GetResult();
            HasFixedResult = true;
            Defender.ActiveSpells.EndSpellsForRoll(Save);
            Defender.ActiveSpells.UseNextRollModifiers(Save, Effect.Source);
        }

        // A reaction or a spell that gives the save a fortune has it rolled twice, the better kept, and a condition that gives it a misfortune the worse. One cancels the
        // other. The spell isn't used when a reaction already gave one.
        private void RollWithFortune()
        {
            bool HasMisfortune = FightRoll.EndMisfortuneConditions(Defender, Save) || (Effect.Source != null && Effect.Source.ActiveSpells.UseTurnFate(Defender));
            bool HasFortune = Effect.Reactions.RollsTwice(Defender);
            if (!HasFortune)
            {
                UsesSpellFortune = !Effect.Reactions.HasFortune(Defender) && Defender.ActiveSpells.UseRollFortune(Save, HasMisfortune);
                HasFortune = UsesSpellFortune;
            }

            IsFateSettled = HasMisfortune || HasFortune;
            if (HasMisfortune == HasFortune || IsFateDisrupted(HasMisfortune))
            {
                return;
            }

            int SecondNatural = RandomHelper.Next(20) + 1;
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Defender).AddText(" rolls the ").AddAction(Save).AddText(" save twice: ").AddNumber(Natural).AddText(" and ")
                .AddNumber(SecondNatural).AddText("."));
            if (HasMisfortune)
            {
                Natural = Math.Min(Natural, SecondNatural);
            }
            else
            {
                Natural = Math.Max(Natural, SecondNatural);
            }
        }

        private bool IsFateDisrupted(bool IsMisfortune)
        {
            FateTwist Twist = FateTwist.Offer(Defender, IsMisfortune);
            FateBonus = Math.Max(FateBonus, Twist.CircumstanceBonus);
            return Twist.IsDisrupted;
        }

        /// <summary>The save is rolled again once its result is known, by a creature that isn't its defender, as a curse that turns a success into a failure.</summary>
        public void RollAgain(KeptRolls KeptRoll)
        {
            IsFateSettled = true;
            if (IsFateDisrupted(KeptRoll == KeptRolls.Worse))
            {
                return;
            }

            int NewNatural = RandomHelper.Next(20) + 1;
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Defender).AddText(" rolls the ").AddAction(Save).AddText(" save again: ").AddNumber(Natural).AddText(", then ")
                .AddNumber(NewNatural).AddText("."));
            if (KeptRoll == KeptRolls.Better)
            {
                Natural = Math.Max(Natural, NewNatural);
            }
            else if (KeptRoll == KeptRolls.Worse)
            {
                Natural = Math.Min(Natural, NewNatural);
            }
            else
            {
                Natural = NewNatural;
            }
        }

        // A failed save without a fortune whose d20 shows the number of a spell on the defender is rolled again.
        private void RerollNumber()
        {
            if (UsesFortune() || GetResult(Natural).Degree >= StrikeDegree.Success)
            {
                return;
            }

            SpellReroll Reroll = Defender.ActiveSpells.RerollNumber(Save, Natural);
            if (Reroll != null)
            {
                Natural = Reroll.Natural;
                FailsCritically = Reroll.IsCriticalFailure;
                UsesSpellFortune = true;
            }
        }

        public bool UsesFortune()
        {
            return UsesSpellFortune || IsFateSettled || Effect.Reactions.HasFortune(Defender);
        }

        public bool HasResult()
        {
            return IsComplete;
        }

        // A spell counteracted before the save was rolled, or an effect the creature is spared from: it affects the creature in no way.
        public bool IsNegated()
        {
            return IsSpared || Effect.Reactions.SparesCreature(Defender) || (Effect.Spell != null && Effect.Spell.Counteracted);
        }

        // The result of the save: the degree of its roll, or of a check a reaction rolled for it when better, changed by the effect's own rules,
        // as its incapacitation, then by the reactions, as an extreme outcome or one degree better.
        public SavingThrowResult GetResult()
        {
            if (HasFixedResult)
            {
                return FixedResult;
            }

            return GetResult(Natural);
        }

        private SavingThrowResult GetResult(int RolledNatural)
        {
            SavingThrowResult RolledResult = GetRolledResult(RolledNatural);
            if (FailsCritically)
            {
                return new SavingThrowResult(StrikeDegree.CriticalFailure, RolledResult.DamageDivisor);
            }

            SaveReactions Reactions = Effect.Reactions;
            StrikeDegree Degree = Reactions.GetBetterCheckDegree(Defender, RolledResult.Degree, DC);
            Degree = Effect.AdjustDegree(Defender, Degree, Reactions.GetIncapacitationLevels(Defender));
            bool ImprovesSuccess = Defender.ActiveSpells.ImprovesSaveSuccess(Effect.ListTraitPath) || Defender.Afflictions.ImprovesSaveSuccess(Effect.AfflictionPath);
            if (Degree == StrikeDegree.Success && ImprovesSuccess)
            {
                Degree = StrikeDegree.CriticalSuccess;
            }

            Degree = Reactions.ChangeDegree(Defender, Degree, ImprovesSuccess || Defender.Combat.ImprovesSaveSuccess(Save));
            return new SavingThrowResult(Degree, RolledResult.DamageDivisor);
        }

        // An armor that covers the defender well enough stands for its quickness against damage.
        private int GetOwnModifier()
        {
            if (Effect.ListDamageType.Count == 0)
            {
                return Bonus;
            }

            return Bonus + Defender.Combat.GetCoveringBonus(Save);
        }

        // The roll's own result with the reactions' bonuses and penalties: a lent modifier when it is better, their status and circumstance bonuses, and a status
        // penalty beyond the defender's own.
        private SavingThrowResult GetRolledResult(int RolledNatural)
        {
            SaveReactions Reactions = Effect.Reactions;
            int SaveModifier = GetOwnModifier();
            PlayerCharacter Lender = Reactions.GetModifierLender(Defender, Save, SaveModifier);
            if (Lender != null)
            {
                SaveModifier = Lender.Combat.GetSaveModifier(Save, 0);
            }

            int ExtraStatusPenalty = Math.Max(0, Reactions.GetStatusPenalty(Defender) - Defender.Combat.GetSaveStatusPenalty(Save));
            int StatusBonus = Math.Max(Math.Max(EffectStatusBonus, Math.Max(NudgeBonus, RerollStatusBonus)), Reactions.GetStatusBonus(Defender));
            StatusBonus = Math.Max(StatusBonus, Defender.ActiveSpells.GetBonusAgainst("Status", Save, Effect.Source));
            int CircumstanceBonus = Math.Max(Reactions.GetCircumstanceBonus(Defender), Defender.ActiveSpells.GetCircumstanceDefense(Effect.ListTraitPath));
            CircumstanceBonus = Math.Max(CircumstanceBonus, Math.Max(Math.Max(RerollBonus, FateBonus), Effect.CircumstanceBonus));
            CircumstanceBonus = Math.Max(CircumstanceBonus, Defender.Afflictions.GetCareBonus(Effect.AfflictionPath));
            if (Effect.Spell != null)
            {
                CircumstanceBonus = Math.Max(CircumstanceBonus, Effect.Spell.GetRecognitionBonus(Defender));
            }

            int CircumstancePenalty = Math.Max(Math.Max(Penalty, Reactions.GetCircumstancePenalty(Defender)), Defender.Afflictions.GetCarePenalty(Effect.AfflictionPath));
            CircumstanceBonus = Math.Max(CircumstanceBonus, Defender.ActiveSpells.GetBonusAgainst("Circumstance", Save, Effect.Source));
            return Defender.Combat.GetSaveResult(Save, RolledNatural, SaveModifier, CircumstancePenalty + ExtraStatusPenalty, DC, StatusBonus, CircumstanceBonus);
        }

        // How many of the 20 natural rolls would succeed at the save as its reactions stand now, for the AI to judge a reaction by.
        public int CountAISucceedingNaturals()
        {
            int SucceedingCount = 0;
            for (int N = 1; N <= 20; N++)
            {
                if (GetResult(N).Degree >= StrikeDegree.Success)
                {
                    SucceedingCount++;
                }
            }

            return SucceedingCount;
        }

        public AIDegreeOdds GetAIDegreeOdds()
        {
            AIDegreeOdds Odds = new AIDegreeOdds();
            if (HasFixedResult)
            {
                Odds.Add(FixedResult.Degree, AIDegreeOdds.NaturalCount);
                return Odds;
            }

            for (int N = 1; N <= AIDegreeOdds.NaturalCount; N++)
            {
                Odds.Add(GetResult(N).Degree, 1);
            }

            return Odds;
        }

        // Two creatures bound to the same fate: when one of these finished saves is a critical failure and the other a success, both become failures.
        public void ShareFailure(DefensiveSave LinkedSave)
        {
            bool IsUneven = GetResult().Degree == StrikeDegree.CriticalFailure && LinkedSave.GetResult().Degree >= StrikeDegree.Success;
            bool IsUnevenForOther = LinkedSave.GetResult().Degree == StrikeDegree.CriticalFailure && GetResult().Degree >= StrikeDegree.Success;
            if (!IsUneven && !IsUnevenForOther)
            {
                return;
            }

            FixedResult = new SavingThrowResult(StrikeDegree.Failure, FixedResult.DamageDivisor);
            LinkedSave.FixedResult = new SavingThrowResult(StrikeDegree.Failure, LinkedSave.FixedResult.DamageDivisor);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Defender).AddText(" and ").AddCombatant(LinkedSave.Defender).AddText(" share their fate: both saves are failures."));
        }

        // The creature that takes the outcome of the save: one a reaction put in the defender's place, or the defender.
        public PlayerCharacter GetAffectedCreature()
        {
            PlayerCharacter Substitute = Effect.Reactions.GetSubstitute(Defender);
            if (Substitute == null)
            {
                return Defender;
            }

            return Substitute;
        }

        public List<PlayerCharacter> GetSharingCreatures()
        {
            return Effect.Reactions.GetSharingCreatures(Defender);
        }

        // A reaction that lessens the effect's damage to the defender joins the reactions to that damage.
        private void ReduceEffectDamage()
        {
            int Reduction = Effect.Reactions.GetDamageReduction(Defender);
            if (Reduction > 0 && Effect.DamageReactions != null)
            {
                DamageProtection Protection = new DamageProtection(Defender, "All", 0);
                Protection.DamageReduction = Reduction;
                Effect.DamageReactions.ListProtection.Add(Protection);
            }
        }

        // Each prediction about the save takes effect: right, its reactor gains its bonus to saves; wrong, the defender takes its penalty to saves, for as long as
        // the spell that made it lasts.
        private void ApplyPredictions()
        {
            bool Succeeded = GetResult().Degree >= StrikeDegree.Success;
            foreach (SaveReaction Prediction in Effect.Reactions.GetPredictions(Defender))
            {
                ActiveSpell PredictionSpell = Prediction.PredictionSpell;
                PlayerCharacter Affected = Defender;
                int Value = -Prediction.PredictionAmount;
                if (Succeeded == Prediction.PredictsSuccess)
                {
                    Affected = Prediction.Reactor;
                    Value = Prediction.PredictionAmount;
                }

                PredictionSpell.ListModifier.Add(new ActiveSpellModifier("Status", Value, "Fortitude,Reflex,Will"));
                PredictionSpell.ListAffected.Add(Affected);
                Prediction.Reactor.ActiveSpells.Add(PredictionSpell);
                CombatLogLine PredictionLine = new CombatLogLine().AddCombatant(Prediction.Reactor).AddText("'s prediction was ");
                if (Succeeded == Prediction.PredictsSuccess)
                {
                    PredictionLine.AddText("right: ");
                }
                else
                {
                    PredictionLine.AddText("wrong: ");
                }

                Fight.ReportOutcome(PredictionLine.AddCombatant(Affected).AddText(" takes ").AddNumber(Value).AddText(" status to saves."));
            }
        }
    }
}
