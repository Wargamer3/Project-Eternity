using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Asks creatures about their reactions to what happens to one creature: every creature, the hurt one first, when a hurt would bring it to 0 Hit Points; the other
    /// creatures in the fight's order once it did, when it would die, once it died and once it gained a condition; every creature, the falling one first, when it lands
    /// from a fall, the waking one first when it regains consciousness after dying, and the one that rolled last about a check; the creature another one touches or grabs;
    /// and the others once it finished a move. A creature a polymorph effect makes bigger, whose Seek failed to find some it can't detect, that another one is about to
    /// move, that landed from a fall without damage, or that completed the last action of its turn, is alone asked about it.
    /// Each creature is asked about its reactions in turn until it uses one or declines them all, and a reaction used is over before the next creature is asked
    /// (EncounterReactionFollowUp). What the reactions do is kept on the hurt (HurtEvent), the death (CreatureDeath) or the landing (FallLanding), and the asking stops
    /// once a reaction kept the creature from 0 Hit Points, from dying or from the fall's damage.
    /// </summary>
    public sealed class EncounterCreatureReactionOffer : EncounterSequence
    {
        public enum CreatureMoments
        {
            WouldBeReducedToZeroHitPoints, ReducedToZeroHitPoints, WouldDie, Dies, LandsFromFall, GainsCondition, CheckResult, RegainsConsciousness, Touches, Grabs, FinishesMove,
            FinishesOwnMove, Grows, SeekFails, WouldBeMoved, CompletesLastAction, CastsOwnSpell, MadeStrikePair, LandedUnharmed,
            SeekFinds, Escapes, Transforms
        }

        private readonly Skirmish Fight;
        private readonly CreatureMoments Moment;
        private readonly string MomentRequirementName;
        private readonly PlayerCharacter Creature;
        // The hurt the creature takes. Null at the moments of its death.
        private readonly HurtEvent Hurt;
        // The creature's death. Null at the moments of its hurt.
        private readonly CreatureDeath Death;
        // The creature's landing from a fall. Null at the other moments.
        private readonly FallLanding Landing;
        // The condition the creature gained. Null at the other moments.
        private readonly ActiveCondition GainedCondition;
        // The check the creature rolled. Null at the other moments.
        private readonly CheckEvent Check;
        // The trigger also keeps the move the creature finished, at that moment.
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

        public EncounterCreatureReactionOffer(Skirmish Fight, CreatureMoments Moment, HurtEvent Hurt)
            : this(Fight, Moment, Hurt.Target, Hurt, null, null, null, null, null)
        {
        }

        public EncounterCreatureReactionOffer(Skirmish Fight, CreatureMoments Moment, CreatureDeath Death)
            : this(Fight, Moment, Death.Creature, null, Death, null, null, null, null)
        {
        }

        public EncounterCreatureReactionOffer(Skirmish Fight, FallLanding Landing)
            : this(Fight, CreatureMoments.LandsFromFall, Landing.Creature, null, null, Landing, null, null, null)
        {
        }

        // Moment: LandedUnharmed, which only the creature that fell answers.
        public EncounterCreatureReactionOffer(Skirmish Fight, CreatureMoments Moment, FallLanding Landing)
            : this(Fight, Moment, Landing.Creature, null, null, Landing, null, null, null)
        {
            ListReactor.Clear();
            ListReactor.Add(Landing.Creature);
        }

        public EncounterCreatureReactionOffer(Skirmish Fight, PlayerCharacter Creature, ActiveCondition GainedCondition)
            : this(Fight, CreatureMoments.GainsCondition, Creature, null, null, null, GainedCondition, null, null)
        {
        }

        public EncounterCreatureReactionOffer(Skirmish Fight, CheckEvent Check)
            : this(Fight, CreatureMoments.CheckResult, Check.Creature, null, null, null, null, Check, null)
        {
        }

        public EncounterCreatureReactionOffer(Skirmish Fight, CreatureMove Move)
            : this(Fight, CreatureMoments.FinishesMove, Move.Mover, null, null, null, null, null, Move)
        {
        }

        // Moment: FinishesOwnMove, which only the mover itself answers.
        public EncounterCreatureReactionOffer(Skirmish Fight, CreatureMoments Moment, CreatureMove Move)
            : this(Fight, Moment, Move.Mover, null, null, null, null, null, Move)
        {
            ListReactor.Clear();
            ListReactor.Add(Move.Mover);
        }

        // The creature regains consciousness after it was dying.
        public EncounterCreatureReactionOffer(Skirmish Fight, PlayerCharacter WakingCreature)
            : this(Fight, CreatureMoments.RegainsConsciousness, WakingCreature, null, null, null, null, null, null)
        {
        }

        // The creature another one is about to move answers it.
        public EncounterCreatureReactionOffer(Skirmish Fight, ForcedMovement Movement)
            : this(Fight, CreatureMoments.WouldBeMoved, Movement.MovedCreature)
        {
            Trigger = new ReactionTrigger(Movement);
        }

        // Moment: Grows or CompletesLastAction, which only the creature itself answers.
        public EncounterCreatureReactionOffer(Skirmish Fight, CreatureMoments Moment, PlayerCharacter AnsweringCreature)
            : this(Fight, Moment, AnsweringCreature, null, null, null, null, null, null)
        {
            ListReactor.Clear();
            ListReactor.Add(AnsweringCreature);
        }

        // The creature takes another shape, which its allies answer.
        public EncounterCreatureReactionOffer(Skirmish Fight, PlayerCharacter TransformedCreature, CombatRelations Relations)
            : this(Fight, CreatureMoments.Transforms, TransformedCreature, null, null, null, null, null, null)
        {
            for (int R = ListReactor.Count - 1; R >= 0; R--)
            {
                if (!Relations.IsAllied(ListReactor[R], TransformedCreature))
                {
                    ListReactor.RemoveAt(R);
                }
            }
        }

        // The creature answers the pair of Strikes it just made at the target, whose results the pair context keeps.
        public EncounterCreatureReactionOffer(Skirmish Fight, PlayerCharacter Striker, PlayerCharacter Target)
            : this(Fight, CreatureMoments.MadeStrikePair, Striker)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            Trigger = new ReactionTrigger(Striker, ListTarget, "", null);
        }

        // The creature answers the spell it casts itself.
        public EncounterCreatureReactionOffer(Skirmish Fight, TriggeringSpell OwnSpell)
            : this(Fight, CreatureMoments.CastsOwnSpell, OwnSpell.SpellUser)
        {
            Trigger = new ReactionTrigger(OwnSpell.SpellUser, OwnSpell.ListTarget, "", null, OwnSpell);
        }

        // Moment: SeekFails or SeekFinds, whose trigger holds the creatures the Seek missed or found, or Escapes, with the creature that held it, if any. Only the creature
        // itself answers.
        public EncounterCreatureReactionOffer(Skirmish Fight, CreatureMoments Moment, PlayerCharacter AnsweringCreature, List<PlayerCharacter> ListOtherCreature)
            : this(Fight, Moment, AnsweringCreature, null, null, null, null, null, null)
        {
            Trigger = new ReactionTrigger(AnsweringCreature, ListOtherCreature, "", null);
            ListReactor.Clear();
            ListReactor.Add(AnsweringCreature);
        }

        // Moment: Touches or Grabs, which only the creature touched or grabbed answers.
        public EncounterCreatureReactionOffer(Skirmish Fight, CreatureMoments Moment, PlayerCharacter TouchingCreature, PlayerCharacter TouchedCreature)
            : this(Fight, Moment, TouchingCreature, null, null, null, null, null, null)
        {
            ListReactor.Clear();
            ListReactor.Add(TouchedCreature);
        }

        private EncounterCreatureReactionOffer(Skirmish Fight, CreatureMoments Moment, PlayerCharacter Creature, HurtEvent Hurt, CreatureDeath Death, FallLanding Landing,
            ActiveCondition GainedCondition, CheckEvent Check, CreatureMove Move)
        {
            this.Fight = Fight;
            this.Moment = Moment;
            this.Creature = Creature;
            this.Hurt = Hurt;
            this.Death = Death;
            this.Landing = Landing;
            this.GainedCondition = GainedCondition;
            this.Check = Check;
            MomentRequirementName = GetMomentRequirementName(Moment);
            Trigger = new ReactionTrigger(Creature, Hurt, Death, Landing, GainedCondition, Check, Move);
            ListReactor = new List<PlayerCharacter>();
            ListReactorReaction = new List<CharacterReaction>();
            // The creature is asked first about a hurt that would bring it to 0 Hit Points, its landing and its waking; the others about the rest, then the creature about
            // its own check.
            if (Moment == CreatureMoments.WouldBeReducedToZeroHitPoints || Moment == CreatureMoments.LandsFromFall || Moment == CreatureMoments.RegainsConsciousness
                || Moment == CreatureMoments.WouldDie)
            {
                ListReactor.Add(Creature);
            }

            foreach (PlayerCharacter Body in Fight.Bodies)
            {
                if (Body != Creature)
                {
                    ListReactor.Add(Body);
                }
            }

            if (Moment == CreatureMoments.CheckResult || Moment == CreatureMoments.GainsCondition)
            {
                ListReactor.Add(Creature);
            }
        }

        private static string GetMomentRequirementName(CreatureMoments Moment)
        {
            switch (Moment)
            {
                case CreatureMoments.WouldBeReducedToZeroHitPoints:
                    return LifeSimRequirement.WouldBeReducedToZeroHitPointsRequirementName;

                case CreatureMoments.ReducedToZeroHitPoints:
                    return LifeSimRequirement.ReducedToZeroHitPointsRequirementName;

                case CreatureMoments.WouldDie:
                    return LifeSimRequirement.WouldDieRequirementName;

                case CreatureMoments.Dies:
                    return LifeSimRequirement.DiesRequirementName;

                case CreatureMoments.LandsFromFall:
                    return LifeSimRequirement.LandsFromFallRequirementName;

                case CreatureMoments.LandedUnharmed:
                    return LifeSimRequirement.LandedUnharmedRequirementName;

                case CreatureMoments.GainsCondition:
                    return LifeSimRequirement.GainsConditionRequirementName;

                case CreatureMoments.RegainsConsciousness:
                    return LifeSimRequirement.RegainsConsciousnessRequirementName;

                case CreatureMoments.Touches:
                    return LifeSimRequirement.TouchedRequirementName;

                case CreatureMoments.Grabs:
                    return LifeSimRequirement.GrabbedRequirementName;

                case CreatureMoments.Escapes:
                    return LifeSimRequirement.EscapesRequirementName;

                case CreatureMoments.Grows:
                    return LifeSimRequirement.GrowsRequirementName;

                case CreatureMoments.Transforms:
                    return LifeSimRequirement.AllyTransformsRequirementName;

                case CreatureMoments.SeekFails:
                    return LifeSimRequirement.SeekFailsRequirementName;

                case CreatureMoments.SeekFinds:
                    return LifeSimRequirement.SeekFindsRequirementName;

                case CreatureMoments.WouldBeMoved:
                    return LifeSimRequirement.WouldBeMovedRequirementName;

                case CreatureMoments.CompletesLastAction:
                    return LifeSimRequirement.CompletesLastActionRequirementName;

                case CreatureMoments.CastsOwnSpell:
                    return LifeSimRequirement.CastsOwnSpellRequirementName;

                case CreatureMoments.MadeStrikePair:
                    return LifeSimRequirement.MadeStrikePairRequirementName;

                case CreatureMoments.FinishesMove:
                    return LifeSimRequirement.OpponentMovedRequirementName;

                case CreatureMoments.FinishesOwnMove:
                    return LifeSimRequirement.FinishedMoveRequirementName;

                default:
                    return LifeSimRequirement.CheckResultRequirementName;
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
                else if (IsSettled())
                {
                    IsComplete = true;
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
                    else if (ActiveReactor == Creature)
                    {
                        AddUnconsciousReactions();
                    }
                }
                else
                {
                    IsComplete = true;
                }
            }
        }

        // What a creature at 0 Hit Points can still answer with: what needs no reaction, as a spirit that gives itself up to save it.
        private void AddUnconsciousReactions()
        {
            foreach (CharacterReaction OwnedReaction in Creature.GetReactions())
            {
                if (OwnedReaction.ActsWithoutReaction)
                {
                    ListReactorReaction.Add(OwnedReaction);
                }
            }
        }

        // True once a reaction kept the creature from 0 Hit Points before the hurt, from dying, or from the fall's damage.
        private bool IsSettled()
        {
            switch (Moment)
            {
                case CreatureMoments.WouldBeReducedToZeroHitPoints:
                    return !FightRoll.WouldReduceToZeroHitPoints(Hurt);

                case CreatureMoments.WouldDie:
                    return Death.IsPrevented;

                case CreatureMoments.LandsFromFall:
                    return Landing.IsDamagePrevented;

                default:
                    return false;
            }
        }

        private string GetTriggerText()
        {
            switch (Moment)
            {
                case CreatureMoments.WouldBeReducedToZeroHitPoints:
                    return Creature.Name + " would be reduced to 0 Hit Points.";

                case CreatureMoments.ReducedToZeroHitPoints:
                    return Creature.Name + " is reduced to 0 Hit Points.";

                case CreatureMoments.WouldDie:
                    return Creature.Name + " would die.";

                case CreatureMoments.Dies:
                    return Creature.Name + " dies.";

                case CreatureMoments.LandsFromFall:
                    return Creature.Name + " lands from a fall of " + Landing.FallFeet.ToString("0") + " feet.";

                case CreatureMoments.LandedUnharmed:
                    return Creature.Name + " landed unharmed from a fall of " + Landing.FallFeet.ToString("0") + " feet.";

                case CreatureMoments.GainsCondition:
                    return Creature.Name + " becomes " + GainedCondition.Name.ToLowerInvariant() + ".";

                case CreatureMoments.RegainsConsciousness:
                    return Creature.Name + " regains consciousness.";

                case CreatureMoments.Touches:
                    return Creature.Name + " touches " + ListReactor[0].Name + ".";

                case CreatureMoments.Grabs:
                    return Creature.Name + " grabs " + ListReactor[0].Name + ".";

                case CreatureMoments.Escapes:
                    return Creature.Name + " escaped.";

                case CreatureMoments.Grows:
                    return Creature.Name + " grows bigger.";

                case CreatureMoments.Transforms:
                    return Creature.Name + " takes another shape.";

                case CreatureMoments.SeekFails:
                    return Creature.Name + " missed something.";

                case CreatureMoments.SeekFinds:
                    return Creature.Name + " found " + Trigger.ListThreatenedCreature[0].Name + ".";

                case CreatureMoments.WouldBeMoved:
                    return Trigger.ForcedMovement.Mover.Name + " would move " + Creature.Name + " " + Trigger.ForcedMovement.DistanceFeet.ToString("0") + " feet.";

                case CreatureMoments.CompletesLastAction:
                    return Creature.Name + " completed the last action of its turn.";

                case CreatureMoments.CastsOwnSpell:
                    return Creature.Name + " casts " + Trigger.Spell.CastSpell.Name + ".";

                case CreatureMoments.MadeStrikePair:
                    return Creature.Name + " struck " + Trigger.ListThreatenedCreature[0].Name + " twice.";

                case CreatureMoments.FinishesMove:
                case CreatureMoments.FinishesOwnMove:
                    return Creature.Name + " moved.";

                default:
                    return Creature.Name + "'s " + CheckEvent.GetRollName(Check.Kind, Check.SkillName) + " roll: " + Check.Degree + ".";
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

            List<PlayerCharacter> ListTargetChoice = OfferedReaction.GetTargetChoices(Fight, Trigger);
            if (ListTargetChoice.Count > 0)
            {
                ReactionTargetChoice = Fight.AskSpellTarget(ActiveReactor, GetTriggerText(), OfferedReaction.ReactionSpell, ListTargetChoice, OfferedReaction.ReactionSpell.HarmsReactionTarget(Trigger));
                return;
            }

            ReactionDecision = Fight.AskCombatDecision(ActiveReactor, GetTriggerText(), "Use " + OfferedReaction.ReactionName, "Decline");
        }

        // The answer can come later: the reactor must still have the reaction and be able to use it. Once it used one, it is asked about no other.
        private void UseOfferedReaction(PlayerCharacter CastTarget)
        {
            if (OfferedReaction.IsKept() && CanUseOfferedReaction() && OfferedReaction.Spend(Fight))
            {
                OfferedReaction.ReportUse(Fight);
                EncounterSequence ReactionCast = OfferedReaction.Activate(Fight, MomentRequirementName, Trigger, CastTarget);
                ReactionFollowUp = new EncounterReactionFollowUp(Fight, OfferedReaction, CastTarget, ReactionCast);
                if (!OfferedReaction.ActsWithoutReaction)
                {
                    NextReactionIndex = ListReactorReaction.Count;
                }
            }
        }

        // The contexts the reaction's requirements read: the reactor facing the creature the moment is about.
        private bool CanUseOfferedReaction()
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = ActiveReactor;
            BattleContext.Opponent = Creature;
            BattleContext.Roll = null;
            BattleContext.Fight = Fight;
            BattleContext.ThreatenedCreature = Creature;
            BattleContext.FinishedMove = Trigger.Move;
            return OfferedReaction.CanUse(Fight, MomentRequirementName, Trigger);
        }
    }
}
