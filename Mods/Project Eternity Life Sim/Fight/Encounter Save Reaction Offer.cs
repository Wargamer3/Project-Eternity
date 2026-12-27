using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Asks the creatures of the fight about their reactions to a saving throw, at one of its moments: before it is rolled, or once its result is known. The creature
    /// saving is asked first, then the others in the fight's order and the source of the effect last, each about its reactions in turn until it uses one or declines
    /// them all. Each reaction used joins the effect's save reactions (SaveReactions), reaching the creature saving.
    /// </summary>
    public sealed class EncounterSaveReactionOffer : EncounterSequence
    {
        public enum SaveMoments { BeforeSave, SaveResult }

        private readonly Skirmish Fight;
        private readonly SaveMoments Moment;
        private readonly string MomentRequirementName;
        private readonly DefensiveSave Save;
        private readonly ReactionTrigger Trigger;
        private readonly List<PlayerCharacter> ListReactor;
        private readonly List<CharacterReaction> ListReactorReaction;
        private int NextReactorIndex;
        private int NextReactionIndex;
        private PlayerCharacter ActiveReactor;
        private CharacterReaction OfferedReaction;
        private EncounterDecision ReactionDecision;
        private SpellTargetChoice ReactionTargetChoice;
        private EncounterReactionFollowUp ReactionFollowUp;

        public EncounterSaveReactionOffer(Skirmish Fight, DefensiveSave Save, SaveMoments Moment)
        {
            this.Fight = Fight;
            this.Save = Save;
            this.Moment = Moment;
            MomentRequirementName = LifeSimRequirement.BeforeSaveRequirementName;
            if (Moment == SaveMoments.SaveResult)
            {
                MomentRequirementName = LifeSimRequirement.SaveResultRequirementName;
            }

            PlayerCharacter Source = Save.Effect.Source;
            PlayerCharacter Defender = Save.Defender;
            List<PlayerCharacter> ListThreatenedCreature = new List<PlayerCharacter>();
            ListThreatenedCreature.Add(Defender);
            Trigger = new ReactionTrigger(Source, ListThreatenedCreature, "", null, Save.Effect.Spell);
            ListReactor = new List<PlayerCharacter>();
            ListReactorReaction = new List<CharacterReaction>();
            ListReactor.Add(Defender);
            foreach (PlayerCharacter Body in Fight.Bodies)
            {
                if (Body != Source && Body != Defender)
                {
                    ListReactor.Add(Body);
                }
            }

            if (Source != null && Source != Defender && Fight.Bodies.Contains(Source))
            {
                ListReactor.Add(Source);
            }
        }

        public override void PlayStages()
        {
            while (!IsComplete)
            {
                if (ReactionFollowUp != null)
                {
                    ReactionFollowUp.PlayStages();
                    if (!ReactionFollowUp.IsComplete)
                    {
                        return;
                    }

                    ReactionFollowUp = null;
                }
                else if (ReactionTargetChoice != null)
                {
                    if (!ReactionTargetChoice.Answered)
                    {
                        return;
                    }

                    PlayerCharacter ChosenTarget = ReactionTargetChoice.ChosenTarget;
                    ReactionTargetChoice = null;
                    if (ChosenTarget != null)
                    {
                        UseOfferedReaction(ChosenTarget);
                    }
                }
                else if (ReactionDecision != null)
                {
                    if (!ReactionDecision.Answered)
                    {
                        return;
                    }

                    bool Accepted = ReactionDecision.Accepted;
                    ReactionDecision = null;
                    if (Accepted)
                    {
                        UseOfferedReaction(OfferedReaction.GetCastTarget(Fight, Trigger));
                    }
                }
                else if (NextReactionIndex < ListReactorReaction.Count)
                {
                    OfferedReaction = ListReactorReaction[NextReactionIndex];
                    NextReactionIndex++;
                    OfferReaction();
                }
                else if (NextReactorIndex < ListReactor.Count)
                {
                    ActiveReactor = ListReactor[NextReactorIndex];
                    NextReactorIndex++;
                    ListReactorReaction.Clear();
                    NextReactionIndex = 0;
                    if (ActiveReactor.CurrentHP > 0)
                    {
                        ListReactorReaction.AddRange(ActiveReactor.GetReactions());
                    }

                }
                else
                {
                    IsComplete = true;
                }
            }
        }

        // Asks the reactor about the offered reaction when it can use it: which creature to cast it at for a spell that needs one, or else whether to use it.
        // The AI skips a reaction it finds not worth it.
        private void OfferReaction()
        {
            if (!OfferedReaction.IsAvailable(Fight) || !CanUseOfferedReaction()
                || (OverworldEncounter.GetManualUser(ActiveReactor) == null && !OfferedReaction.IsWorthAI(Fight, MomentRequirementName, Trigger)))
            {
                return;
            }

            if (OfferedReaction.ActsWithoutReaction)
            {
                UseOfferedReaction(OfferedReaction.GetCastTarget(Fight, Trigger));
                return;
            }

            string TriggerText = GetTriggerText();
            List<PlayerCharacter> ListTargetChoice = OfferedReaction.GetTargetChoices(Fight, Trigger);
            if (ListTargetChoice.Count > 0)
            {
                ReactionTargetChoice = Fight.AskSpellTarget(ActiveReactor, TriggerText, OfferedReaction.ReactionSpell, ListTargetChoice, OfferedReaction.ReactionSpell.HarmsReactionTarget(Trigger));
                return;
            }

            ReactionDecision = Fight.AskCombatDecision(ActiveReactor, TriggerText, "Use " + OfferedReaction.ReactionName, "Decline");
        }

        private string GetTriggerText()
        {
            if (Moment == SaveMoments.BeforeSave)
            {
                return Save.Defender.Name + " is about to attempt a " + Save.Save + " save against " + Save.Effect.EffectName + ".";
            }

            return Save.Defender.Name + "'s " + Save.Save + " save against " + Save.Effect.EffectName + " is a " + FightRoll.DegreeName(Save.GetResult().Degree) + ".";
        }

        // The answer can come later: the reactor must still have the reaction and be able to use it. Once it used one, it is asked about no other.
        private void UseOfferedReaction(PlayerCharacter CastTarget)
        {
            if (OfferedReaction.IsKept() && CanUseOfferedReaction() && OfferedReaction.Spend(Fight))
            {
                OfferedReaction.ReportUse(Fight);
                SaveReaction UsedReaction = new SaveReaction(OfferedReaction.ReactionName, ActiveReactor);
                UsedReaction.ListCreature.Add(Save.Defender);
                Save.Effect.Reactions.ListUsedReaction.Add(UsedReaction);
                LifeSimCharacterParams.GlobalParams.SaveContext.UsedReaction = UsedReaction;
                EncounterSequence ReactionCast = OfferedReaction.Activate(Fight, MomentRequirementName, Trigger, CastTarget);
                ReactionFollowUp = new EncounterReactionFollowUp(Fight, OfferedReaction, CastTarget, ReactionCast);
                if (!OfferedReaction.ActsWithoutReaction)
                {
                    NextReactionIndex = ListReactorReaction.Count;
                }
            }
        }

        // The contexts the reaction's requirements read: the reactor facing the source of the effect, the creature saving, the save, and the roll against it.
        private bool CanUseOfferedReaction()
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            BattleContext.Self = ActiveReactor;
            BattleContext.Opponent = Save.Effect.Source;
            BattleContext.Roll = null;
            BattleContext.Fight = Fight;
            BattleContext.ThreatenedCreature = Save.Defender;
            StrikeDegree Degree = StrikeDegree.Failure;
            if (Moment == SaveMoments.SaveResult)
            {
                Degree = Save.GetResult().Degree;
            }

            Params.SaveContext.Save = Save;
            Params.SaveContext.Degree = Degree;
            Params.SaveContext.UsedReaction = null;
            LifeSimDefensiveRollContext RollContext = Params.DefensiveRollContext;
            RollContext.RollKind = DefensiveRollKinds.Save;
            RollContext.Degree = Degree;
            RollContext.UsesFortune = Save.UsesFortune();
            return OfferedReaction.CanUse(Fight, MomentRequirementName, Trigger);
        }
    }
}
