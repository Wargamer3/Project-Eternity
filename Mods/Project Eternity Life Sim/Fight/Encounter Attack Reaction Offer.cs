using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Asks the creatures of the fight about their reactions to an attack, one reactor at a time: the target first, then the others in the fight's order,
    /// each about its reactions in turn until it uses one or declines them all. Their requirements say which attacks they react to, as one against an ally.
    /// Offered before the attack is rolled, once it would hit, and once it has missed. Each reaction used joins the attack's reactions.
    /// </summary>
    public sealed class EncounterAttackReactionOffer : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter Target;
        // The attack is a Strike rather than a spell attack, and a ranged attack rather than a melee one.
        private readonly bool IsStrike;
        private readonly bool IsRanged;
        // The roll of the attack, which the requirements on a Strike's weapon read.
        private readonly StrikeRoll Roll;
        // Before Targeted By Attack, Targeted Attack Would Hit or After Targeted Attack Missed.
        private readonly string MomentRequirementName;
        // The degree of the attack, once it is rolled. Before the roll, it isn't read.
        private readonly StrikeDegree Degree;
        // Once the attack would hit, the lowest circumstance bonus to Armor Class that would make its degree worse. 0 when none would, and at the other moments.
        private readonly int ArmorThatHelps;
        private readonly AttackReactions Reactions;
        private readonly ReactionTrigger Trigger;
        private readonly List<PlayerCharacter> ListReactor;
        private readonly List<CharacterReaction> ListReactorReaction;
        private int NextReactorIndex;
        private int NextReactionIndex;
        private PlayerCharacter ActiveReactor;
        private CharacterReaction OfferedReaction;
        private EncounterDecision ReactionDecision;
        // The creature the reactor chooses for a reaction spell that needs one, as the one a transposition swaps in.
        private SpellTargetChoice ReactionTargetChoice;
        private EncounterReactionFollowUp ReactionFollowUp;

        // What the reactions used once the attack missed then do, for the game to play in order.
        public readonly List<EncounterSequence> ListReactionSequence;

        /// <param name="AttackName">The weapon, spell or ability the attack is made with.</param>
        public EncounterAttackReactionOffer(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, bool IsStrike, bool IsRanged, StrikeRoll Roll, string AttackName,
            StrikeDegree Degree, string MomentRequirementName, AttackReactions Reactions)
            : this(Fight, Attacker, Target, IsStrike, IsRanged, Roll, AttackName, Degree, MomentRequirementName, Reactions, null)
        {
        }

        /// <param name="AttackSpell">The spell of a spell attack, which a reaction can counteract. Null for a Strike.</param>
        public EncounterAttackReactionOffer(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, bool IsStrike, bool IsRanged, StrikeRoll Roll, string AttackName,
            StrikeDegree Degree, string MomentRequirementName, AttackReactions Reactions, TriggeringSpell AttackSpell)
            : this(Fight, Attacker, Target, IsStrike, IsRanged, Roll, AttackName, Degree, MomentRequirementName, Reactions, AttackSpell, 0)
        {
        }

        /// <param name="ArmorThatHelps">Once the attack would hit, the lowest circumstance bonus to Armor Class that would make its degree worse. 0 when none would.</param>
        public EncounterAttackReactionOffer(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, bool IsStrike, bool IsRanged, StrikeRoll Roll, string AttackName,
            StrikeDegree Degree, string MomentRequirementName, AttackReactions Reactions, TriggeringSpell AttackSpell, int ArmorThatHelps)
        {
            this.Degree = Degree;
            this.ArmorThatHelps = ArmorThatHelps;
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.Target = Target;
            this.IsStrike = IsStrike;
            this.IsRanged = IsRanged;
            this.Roll = Roll;
            this.MomentRequirementName = MomentRequirementName;
            this.Reactions = Reactions;
            Weapon StrikeWeapon = null;
            if (IsStrike)
            {
                StrikeWeapon = Roll.Weapon;
            }

            List<PlayerCharacter> ListThreatenedCreature = new List<PlayerCharacter>();
            ListThreatenedCreature.Add(Target);
            Trigger = new ReactionTrigger(Attacker, ListThreatenedCreature, ReactionTrigger.GetAttackSource(AttackName, IsRanged), StrikeWeapon, AttackSpell);
            ListReactor = new List<PlayerCharacter>();
            ListReactorReaction = new List<CharacterReaction>();
            ListReactionSequence = new List<EncounterSequence>();
            // A character does not react against its own attack.
            if (Attacker != Target)
            {
                ListReactor.Add(Target);
            }

            foreach (PlayerCharacter Body in Fight.Bodies)
            {
                if (Body != Attacker && Body != Target)
                {
                    ListReactor.Add(Body);
                }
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

            bool ChoosesOption = OfferedReaction.HasOption() && OverworldEncounter.GetManualUser(ActiveReactor) != null;
            if (OfferedReaction.ActsWithoutReaction && !ChoosesOption)
            {
                UseOfferedReaction(OfferedReaction.GetCastTarget(Fight, Trigger));
                return;
            }

            string TriggerText = Attacker.Name + " targets " + Target.Name + ".";
            if (MomentRequirementName == LifeSimRequirement.TargetedAttackWouldHitRequirementName)
            {
                TriggerText = Attacker.Name + "'s attack would hit " + Target.Name + ".";
            }
            else if (MomentRequirementName == LifeSimRequirement.AfterTargetedAttackMissedRequirementName)
            {
                TriggerText = Attacker.Name + " misses " + Target.Name + ".";
            }
            else if (MomentRequirementName == LifeSimRequirement.TargetedAttackHitRequirementName)
            {
                TriggerText = Attacker.Name + " hits " + Target.Name + ".";
            }
            else if (MomentRequirementName == LifeSimRequirement.AfterTargetedAttackRollRequirementName)
            {
                TriggerText = Attacker.Name + "'s attack on " + Target.Name + " is rolled.";
            }

            List<PlayerCharacter> ListTargetChoice = OfferedReaction.GetTargetChoices(Fight, Trigger);
            if (ListTargetChoice.Count > 0)
            {
                ReactionTargetChoice = Fight.AskSpellTarget(ActiveReactor, TriggerText, OfferedReaction.ReactionSpell, ListTargetChoice, OfferedReaction.ReactionSpell.HarmsReactionTarget(Trigger));
                return;
            }

            ReactionDecision = Fight.AskCombatDecision(ActiveReactor, TriggerText, "Use " + OfferedReaction.ReactionName, "Decline");
        }

        // The answer can come later: the reactor must still have the reaction and be able to use it. Once it used one, it is asked about no other.
        private void UseOfferedReaction(PlayerCharacter CastTarget)
        {
            if (OfferedReaction.IsKept() && CanUseOfferedReaction() && OfferedReaction.Spend(Fight))
            {
                OfferedReaction.ReportUse(Fight);
                TargetedAttackReaction UsedReaction = new TargetedAttackReaction(OfferedReaction.ReactionName, ActiveReactor);
                Reactions.ListUsedReaction.Add(UsedReaction);
                LifeSimTargetedAttackContext TargetedAttackContext = LifeSimCharacterParams.GlobalParams.TargetedAttackContext;
                TargetedAttackContext.UsedReaction = UsedReaction;
                TargetedAttackContext.ReactionSequence = null;
                EncounterSequence ReactionCast = OfferedReaction.Activate(Fight, MomentRequirementName, Trigger, CastTarget);
                if (TargetedAttackContext.ReactionSequence != null)
                {
                    ListReactionSequence.Add(TargetedAttackContext.ReactionSequence);
                }

                ReactionFollowUp = new EncounterReactionFollowUp(Fight, OfferedReaction, CastTarget, ReactionCast);
                if (!OfferedReaction.ActsWithoutReaction)
                {
                    NextReactionIndex = ListReactorReaction.Count;
                }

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
            BattleContext.Opponent = Attacker;
            BattleContext.Roll = Roll;
            BattleContext.Fight = Fight;
            BattleContext.ThreatenedCreature = Target;
            LifeSimTargetedAttackContext TargetedAttackContext = LifeSimCharacterParams.GlobalParams.TargetedAttackContext;
            TargetedAttackContext.IsStrike = IsStrike;
            TargetedAttackContext.IsRanged = IsRanged;
            TargetedAttackContext.Degree = Degree;
            TargetedAttackContext.ArmorThatHelps = ArmorThatHelps;
            TargetedAttackContext.Reactions = Reactions;

            return OfferedReaction.CanUse(Fight, MomentRequirementName, Trigger);
        }
    }
}
