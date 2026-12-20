using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Asks the creatures of the fight about their reactions to the damage an effect would deal to a creature, once it is rolled and its save is known and before
    /// the creature's resistances: the creature first, then the others in the fight's order, each about its reactions in turn until it uses one or declines them all.
    /// The creature that deals the damage isn't asked. What the reactions do joins the effect's damage reactions (DamageReactions).
    /// </summary>
    public sealed class EncounterDamageReactionOffer : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Source;
        private readonly PlayerCharacter Target;
        private readonly Dictionary<string, int> DicDamageByType;
        // The roll of the effect, which the requirements on a Strike's weapon read. Null for an effect without one.
        private readonly StrikeRoll Roll;
        private readonly string EffectName;
        private readonly DamageReactions Reactions;
        private readonly ReactionTrigger Trigger;
        private readonly List<PlayerCharacter> ListReactor;
        private readonly List<CharacterReaction> ListReactorReaction;
        private int NextReactorIndex;
        private int NextReactionIndex;
        private PlayerCharacter ActiveReactor;
        private CharacterReaction OfferedReaction;
        private EncounterDecision ReactionDecision;
        private ReactionTargetChoice ReactionTargetChoice;

        /// <param name="ListThreatenedCreature">The creatures the effect damages, the target first, as all the creatures in an area.</param>
        public EncounterDamageReactionOffer(Skirmish Fight, PlayerCharacter Source, List<PlayerCharacter> ListThreatenedCreature, Dictionary<string, int> DicDamageByType, StrikeRoll Roll,
            string EffectName, DamageReactions Reactions)
        {
            this.Fight = Fight;
            this.Source = Source;
            Target = ListThreatenedCreature[0];
            this.DicDamageByType = DicDamageByType;
            this.Roll = Roll;
            this.EffectName = EffectName;
            this.Reactions = Reactions;
            Trigger = new ReactionTrigger(Source, ListThreatenedCreature, "");
            ListReactor = new List<PlayerCharacter>();
            ListReactorReaction = new List<CharacterReaction>();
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

            int TotalDamage = 0;
            foreach (int TypeDamage in DicDamageByType.Values)
            {
                TotalDamage += TypeDamage;
            }

            // Damage that wouldn't be dealt asks nothing.
            if (TotalDamage <= 0)
            {
                ListReactor.Clear();
            }
        }

        public override void PlayStages()
        {
            while (!IsComplete)
            {
                if (ReactionTargetChoice != null)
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
            if (!Fight.HasReaction(ActiveReactor, OfferedReaction.ReactionName) || !CanUseOfferedReaction()
                || (OverworldEncounter.GetManualUser(ActiveReactor) == null && !OfferedReaction.IsWorthAI(Fight, LifeSimRequirement.WouldTakeDamageRequirementName, Trigger)))
            {
                return;
            }

            string TriggerText = Source.Name + "'s " + EffectName + " would damage " + Target.Name + ".";
            List<PlayerCharacter> ListTargetChoice = OfferedReaction.GetTargetChoices(Fight, Trigger);
            if (ListTargetChoice.Count > 0)
            {
                ReactionTargetChoice = Fight.AskReactionTarget(ActiveReactor, TriggerText, OfferedReaction.ReactionSpell, ListTargetChoice);
                return;
            }

            ReactionDecision = Fight.AskCombatDecision(ActiveReactor, TriggerText, "Use " + OfferedReaction.ReactionName, "Decline");
        }

        // The answer can come later: the reactor must still have the reaction and be able to use it. Once it used one, it is asked about no other.
        private void UseOfferedReaction(PlayerCharacter CastTarget)
        {
            if (OfferedReaction.IsKept() && CanUseOfferedReaction() && Fight.SpendReaction(ActiveReactor, OfferedReaction.ReactionName))
            {
                OfferedReaction.Activate(Fight, LifeSimRequirement.WouldTakeDamageRequirementName, Trigger, CastTarget);
                NextReactionIndex = ListReactorReaction.Count;
            }
        }

        private bool CanUseOfferedReaction()
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = ActiveReactor;
            BattleContext.Opponent = Source;
            BattleContext.Roll = Roll;
            BattleContext.Fight = Fight;
            BattleContext.ThreatenedCreature = Target;
            LifeSimIncomingDamageContext IncomingDamageContext = LifeSimCharacterParams.GlobalParams.IncomingDamageContext;
            IncomingDamageContext.Source = Source;
            IncomingDamageContext.DicDamageByType = DicDamageByType;
            IncomingDamageContext.Reactions = Reactions;

            return OfferedReaction.CanUse(Fight, LifeSimRequirement.WouldTakeDamageRequirementName, Trigger);
        }
    }
}
