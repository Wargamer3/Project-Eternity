using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Asks the creatures of the fight about their reactions to the damage of an effect to a creature, at one of its moments: once it is rolled and its save known,
    /// before the creature's resistances, every creature but the source, the creature first; once the creature took it, every creature, the creature first and the
    /// source last; then the source alone about the damage it dealt. Each creature is asked about its reactions in turn until it uses one or declines them all.
    /// What the reactions do joins the effect's damage reactions (DamageReactions).
    /// </summary>
    public sealed class EncounterDamageReactionOffer : EncounterSequence
    {
        public enum DamageMoments { WouldTakeDamage, TookDamage, DealtDamage }

        private readonly Skirmish Fight;
        private readonly DamageMoments Moment;
        private readonly string MomentRequirementName;
        private readonly DamageEvent Damage;
        private readonly ReactionTrigger Trigger;
        private readonly List<PlayerCharacter> ListReactor;
        private readonly List<CharacterReaction> ListReactorReaction;
        private int NextReactorIndex;
        private int NextReactionIndex;
        private PlayerCharacter ActiveReactor;
        private CharacterReaction OfferedReaction;
        // The options of the offered reaction its player chooses among now. Empty for a reaction without options.
        private readonly List<CharacterReaction> ListOfferedOption;
        private EncounterDecision ReactionDecision;
        private SpellTargetChoice ReactionTargetChoice;
        private SpaceChoice ReactionDestinationChoice;
        private PlayerCharacter ChosenCastTarget;
        private EncounterReactionFollowUp ReactionFollowUp;
        // The reactor used its reaction to the damage.
        private bool HasReacted;

        public EncounterDamageReactionOffer(Skirmish Fight, DamageMoments Moment, DamageEvent Damage)
        {
            this.Fight = Fight;
            this.Moment = Moment;
            this.Damage = Damage;
            MomentRequirementName = GetMomentRequirementName(Moment);
            Trigger = new ReactionTrigger(Damage.Source, Damage.ListThreatenedCreature, "", Damage.GetStrikeWeapon());
            ListReactor = new List<PlayerCharacter>();
            ListReactorReaction = new List<CharacterReaction>();
            ListOfferedOption = new List<CharacterReaction>();
            PlayerCharacter Source = Damage.Source;
            PlayerCharacter Target = Damage.Target;
            if (Moment == DamageMoments.DealtDamage)
            {
                ListReactor.Add(Source);
            }
            else
            {
                if (Target != Source)
                {
                    ListReactor.Add(Target);
                }

                foreach (PlayerCharacter Body in Fight.Bodies)
                {
                    if (Body != Source && Body != Target)
                    {
                        ListReactor.Add(Body);
                    }
                }

                if (Moment == DamageMoments.TookDamage && Fight.Bodies.Contains(Source))
                {
                    ListReactor.Add(Source);
                }
            }

            // Damage that wouldn't be dealt, or that was all prevented, asks nothing.
            if ((Moment == DamageMoments.WouldTakeDamage && Damage.GetRolledDamage() <= 0) || (Moment != DamageMoments.WouldTakeDamage && Damage.DamageTaken <= 0))
            {
                ListReactor.Clear();
            }
        }

        private static string GetMomentRequirementName(DamageMoments Moment)
        {
            switch (Moment)
            {
                case DamageMoments.WouldTakeDamage:
                    return LifeSimRequirement.WouldTakeDamageRequirementName;

                case DamageMoments.TookDamage:
                    return LifeSimRequirement.TookDamageRequirementName;

                default:
                    return LifeSimRequirement.DealtDamageRequirementName;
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
                else if (ReactionDestinationChoice != null)
                {
                    if (!ReactionDestinationChoice.Answered)
                    {
                        return;
                    }

                    SpaceChoice AnsweredChoice = ReactionDestinationChoice;
                    ReactionDestinationChoice = null;
                    if (AnsweredChoice.HasDestination)
                    {
                        UseOfferedReaction(ChosenCastTarget, AnsweredChoice);
                    }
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
                        AskDestinationOrUse(ChosenTarget);
                    }
                }
                else if (ReactionDecision != null)
                {
                    if (!ReactionDecision.Answered)
                    {
                        return;
                    }

                    EncounterDecision AnsweredDecision = ReactionDecision;
                    ReactionDecision = null;
                    if (AnsweredDecision.Accepted)
                    {
                        AcceptOfferedReaction(AnsweredDecision.AcceptedIndex);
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
                    HasReacted = false;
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
            if ((HasReacted && !OfferedReaction.ActsWithoutReaction) || !OfferedReaction.IsAvailable(Fight) || !CanUseOfferedReaction()
                || (OverworldEncounter.GetManualUser(ActiveReactor) == null && !OfferedReaction.IsWorthAI(Fight, MomentRequirementName, Trigger)))
            {
                return;
            }

            FindOfferedOptions();
            if (ListOfferedOption.Count > 0)
            {
                List<string> ListOptionLabel = new List<string>();
                foreach (CharacterReaction OfferedOption in ListOfferedOption)
                {
                    ListOptionLabel.Add(OfferedOption.GetOptionName());
                }

                ReactionDecision = Fight.AskCombatDecision(ActiveReactor, GetTriggerText() + " " + OfferedReaction.ReactionSpell.CastSpell.Name + "?", ListOptionLabel, "Decline");
                return;
            }

            // One that needs no reaction acts at once, unless its user has to choose a creature.
            List<PlayerCharacter> ListTargetChoice = OfferedReaction.GetTargetChoices(Fight, Trigger);
            if (OfferedReaction.ActsWithoutReaction && ListTargetChoice.Count == 0)
            {
                UseOfferedReaction(OfferedReaction.GetCastTarget(Fight, Trigger), null);
                return;
            }

            string TriggerText = GetTriggerText();
            if (ListTargetChoice.Count > 0)
            {
                ReactionTargetChoice = Fight.AskSpellTarget(ActiveReactor, TriggerText, OfferedReaction.ReactionSpell, ListTargetChoice, OfferedReaction.ReactionSpell.HarmsReactionTarget(Trigger));
                return;
            }

            ReactionDecision = Fight.AskCombatDecision(ActiveReactor, TriggerText, "Use " + OfferedReaction.ReactionName, "Decline");
        }

        // The usable options of the offered reaction, when a player chooses. The AI takes the first one it finds worth it.
        private void FindOfferedOptions()
        {
            ListOfferedOption.Clear();
            if (!OfferedReaction.HasOption() || OverworldEncounter.GetManualUser(ActiveReactor) == null)
            {
                return;
            }

            ListOfferedOption.Add(OfferedReaction);
            CharacterReaction FirstOption = OfferedReaction;
            while (NextReactionIndex < ListReactorReaction.Count && ListReactorReaction[NextReactionIndex].CastsSameSpellAs(FirstOption))
            {
                OfferedReaction = ListReactorReaction[NextReactionIndex];
                NextReactionIndex++;
                if (OfferedReaction.IsAvailable(Fight) && CanUseOfferedReaction())
                {
                    ListOfferedOption.Add(OfferedReaction);
                }
            }

            OfferedReaction = FirstOption;
        }

        private void AcceptOfferedReaction(int AcceptedIndex)
        {
            if (ListOfferedOption.Count > 0)
            {
                OfferedReaction = ListOfferedOption[AcceptedIndex];
                List<PlayerCharacter> ListTargetChoice = OfferedReaction.GetTargetChoices(Fight, Trigger);
                if (ListTargetChoice.Count > 0)
                {
                    ReactionTargetChoice = Fight.AskSpellTarget(ActiveReactor, GetTriggerText(), OfferedReaction.ReactionSpell, ListTargetChoice, OfferedReaction.ReactionSpell.HarmsReactionTarget(Trigger));
                    return;
                }
            }

            AskDestinationOrUse(OfferedReaction.GetCastTarget(Fight, Trigger));
        }

        private string GetTriggerText()
        {
            switch (Moment)
            {
                case DamageMoments.WouldTakeDamage:
                    return Damage.Source.Name + "'s " + Damage.EffectName + " would damage " + Damage.Target.Name + ".";

                default:
                    return Damage.Source.Name + "'s " + Damage.EffectName + " dealt " + Damage.DamageTaken + " damage to " + Damage.Target.Name + ".";
            }
        }

        // A reaction spell that teleports its user asks where to, before it is cast (SpaceChoice).
        private void AskDestinationOrUse(PlayerCharacter CastTarget)
        {
            if (OfferedReaction.ReactionSpell != null && OfferedReaction.ReactionSpell.GetReactionTeleportRangeFeet(Trigger) > 0)
            {
                ChosenCastTarget = CastTarget;
                ReactionDestinationChoice = Fight.AskReactionDestination(ActiveReactor, OfferedReaction.ReactionSpell, Trigger, GetTriggerText());
                return;
            }

            UseOfferedReaction(CastTarget, null);
        }

        // The answer can come later: the reactor must still have the reaction and be able to use it. Once it used one, it is asked about no other, but what needs no reaction
        // still acts, as a shield that flashes when it blocks.
        private void UseOfferedReaction(PlayerCharacter CastTarget, SpaceChoice DestinationChoice)
        {
            if (OfferedReaction.IsKept() && CanUseOfferedReaction() && OfferedReaction.Spend(Fight))
            {
                OfferedReaction.ReportUse(Fight);
                EncounterSequence ReactionCast = OfferedReaction.Activate(Fight, MomentRequirementName, Trigger, CastTarget, DestinationChoice);
                ReactionFollowUp = new EncounterReactionFollowUp(Fight, OfferedReaction, CastTarget, ReactionCast);
                if (!OfferedReaction.ActsWithoutReaction)
                {
                    HasReacted = true;
                }

                // A spell or an action used for free, as after a critical hit, isn't used again with a reaction.
                while (NextReactionIndex < ListReactorReaction.Count && ListReactorReaction[NextReactionIndex].CastsSameSpellAs(OfferedReaction))
                {
                    NextReactionIndex++;
                }
            }
        }

        private bool CanUseOfferedReaction()
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = ActiveReactor;
            BattleContext.Opponent = Damage.Source;
            BattleContext.Roll = Damage.Roll;
            BattleContext.Fight = Fight;
            BattleContext.ThreatenedCreature = Damage.Target;
            Damage.WriteContext(LifeSimCharacterParams.GlobalParams.DamageContext);
            if (Moment == DamageMoments.DealtDamage)
            {
                // The source reacts to the creature it damaged.
                BattleContext.Opponent = Damage.Target;
            }

            return OfferedReaction.CanUse(Fight, MomentRequirementName, Trigger);
        }
    }
}
