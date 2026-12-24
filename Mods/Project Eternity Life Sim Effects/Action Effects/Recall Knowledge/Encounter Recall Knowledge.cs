using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Recall Knowledge: the user asks one question about a creature it perceives and makes a secret check. It gets the answer on a success, with a second question on a
    // critical success, nothing on a failure, and a false answer that looks like a true one on a critical failure. Only its side reads the answer.
    public static class EncounterRecallKnowledge
    {
        // The creatures the user can ask something about.
        public static List<PlayerCharacter> GetTargets(Skirmish Fight, PlayerCharacter User, CharacterCapability Capability)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter Creature in Fight.Bodies)
            {
                if (CanStudy(Fight, User, Capability, Creature))
                {
                    ListTarget.Add(Creature);
                }
            }

            return ListTarget;
        }

        // The questions the user has no answer to yet, true or false.
        public static List<EncounterKnowledge.Questions> GetQuestions(Skirmish Fight, PlayerCharacter User, PlayerCharacter Creature)
        {
            KnowledgeAttempts Attempts = Fight.Knowledge.GetAttempts(User, Creature);
            List<EncounterKnowledge.Questions> ListQuestion = new List<EncounterKnowledge.Questions>();
            foreach (EncounterKnowledge.Questions OpenQuestion in CreatureFacts.GetQuestions(Creature))
            {
                if (!Attempts.HasAsked(OpenQuestion))
                {
                    ListQuestion.Add(OpenQuestion);
                }
            }

            return ListQuestion;
        }

        // Returns false when the user can't ask it now.
        public static bool Use(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability Capability, RecallKnowledgeRules Rules, PlayerCharacter Creature,
            EncounterKnowledge.Questions Question, int Natural)
        {
            Skirmish Fight = Encounter.Fight;
            int Cost = Encounter.GetActionCostOn(User, Capability, Creature);
            bool CanUse = Encounter.CanAct(User) && Encounter.HasEncounterCapability(User, Capability) && User.Combat.ActionsLeft >= Cost;
            if (!CanUse || !CanStudy(Fight, User, Capability, Creature) || !GetQuestions(Fight, User, Creature).Contains(Question))
            {
                Fight.LastResult = "Cannot use " + Capability.Name + " on this creature now.";
                return false;
            }

            FreeActionOffer Offer = User.Combat.GetFreeActionOffer(Capability, Creature);
            if (Offer != null && Offer.ContinuesLastAction)
            {
                User.Combat.CloseFreeActionOffer(Offer);
                TellAnswer(Fight, User, Creature, Question, CreatureFacts.GetAnswer(Creature, Question));
                return true;
            }

            int ItemBonus = 0;
            int CircumstanceBonus = 0;
            if (Offer != null)
            {
                ItemBonus = Offer.ItemBonus;
                CircumstanceBonus = Offer.CircumstanceBonus;
                Offer.StartCooldown(User);
            }

            User.Combat.SpendEncounterActions(Cost);
            RecallKnowledgeCheck KnowledgeCheck = Rules.GetEasiestCheck(User, Creature, ItemBonus);
            CreatureAction KnowledgeAction = new CreatureAction(Fight, User, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            Fight.StartAction(KnowledgeAction, new EncounterRecallKnowledgeAction(Encounter, User, Capability, KnowledgeCheck, CircumstanceBonus, Creature, Question, Natural));
            return true;
        }

        // What the action does once nobody stopped it.
        public static void AnswerQuestion(Skirmish Fight, PlayerCharacter User, CharacterCapability Capability, RecallKnowledgeCheck KnowledgeCheck, int CircumstanceBonus,
            PlayerCharacter Creature, EncounterKnowledge.Questions Question, int Natural)
        {
            Fight.Report(new CombatLogLine().AddCombatant(User).AddText(" used ").AddAction(Capability.Name).AddText(" on ").AddCombatant(Creature).AddText("."));
            KnowledgeAttempts Attempts = Fight.Knowledge.GetAttempts(User, Creature);
            StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(User, Creature, KnowledgeCheck.SkillPath, Natural, KnowledgeCheck.Modifier + CircumstanceBonus,
                KnowledgeCheck.CircumstancePenalty, KnowledgeCheck.DifficultyClass + Attempts.GetDifficultyAdjustment());
            if (Attempts.IsMistaken())
            {
                Degree = StrikeDegree.Failure;
            }

            switch (Degree)
            {
                case StrikeDegree.CriticalSuccess:
                    Attempts.NoteSuccess();
                    TellAnswer(Fight, User, Creature, Question, CreatureFacts.GetAnswer(Creature, Question));
                    if (GetQuestions(Fight, User, Creature).Count > 0)
                    {
                        User.Combat.OfferFreeAction(new FreeActionOffer(Capability.RelativePath, Creature));
                    }
                    break;

                case StrikeDegree.Success:
                    Attempts.NoteSuccess();
                    TellAnswer(Fight, User, Creature, Question, CreatureFacts.GetAnswer(Creature, Question));
                    break;

                case StrikeDegree.Failure:
                    Attempts.NoteFailure();
                    Fight.ReportLearned(User, new CombatLogLine().AddCombatant(User).AddText(" recalls nothing about ").AddCombatant(Creature).AddText("."));
                    break;

                default:
                    Attempts.NoteMistake();
                    TellAnswer(Fight, User, Creature, Question, CreatureFacts.GetFalseAnswer(Creature, Question));
                    break;
            }

            PlayKnowledgeMoment(Fight, User, Creature, KnowledgeCheck.SkillPath, Degree);
        }

        // What the traits and feats of the user do once it knows how well it did (Life Sim After Recall Knowledge), as what a hunter tells its allies about its prey.
        private static void PlayKnowledgeMoment(Skirmish Fight, PlayerCharacter User, PlayerCharacter Creature, string SkillPath, StrikeDegree Degree)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            LifeSimSpellCastContext SpellCastContext = LifeSimCharacterParams.GlobalParams.SpellCastContext;
            ReactionTrigger CastTrigger = SpellCastContext.Trigger;
            CheckEvent KnowledgeResult = new CheckEvent(User, CheckEvent.CheckKinds.Skill, SkillPath, Degree);
            SpellCastContext.Trigger = new ReactionTrigger(User, null, null, null, null, KnowledgeResult, null);
            foreach (BaseAutomaticSkill ActiveSkill in User.GetTraitSkills())
            {
                BattleContext.Self = User;
                BattleContext.Opponent = Creature;
                BattleContext.Roll = null;
                BattleContext.Fight = Fight;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterRecallKnowledgeRequirementName);
            }

            SpellCastContext.Trigger = CastTrigger;
        }

        private static bool CanStudy(Skirmish Fight, PlayerCharacter User, CharacterCapability Capability, PlayerCharacter Creature)
        {
            if (Creature.CurrentHP <= 0 || Creature == User || Fight.Relations.IsAllied(User, Creature) || !EncounterAwareness.CanTarget(Fight, User, Creature)
                || GetQuestions(Fight, User, Creature).Count == 0)
            {
                return false;
            }

            FreeActionOffer Offer = User.Combat.GetFreeActionOffer(Capability, Creature);
            return Fight.Knowledge.GetAttempts(User, Creature).CanContinue() || (Offer != null && Offer.ContinuesLastAction);
        }

        private static void TellAnswer(Skirmish Fight, PlayerCharacter User, PlayerCharacter Creature, EncounterKnowledge.Questions Question, string Answer)
        {
            Fight.Knowledge.GetAttempts(User, Creature).NoteAnswer(Question);
            Fight.Knowledge.NoteFact(User.Combat.Side, Creature, Question, Answer);
            Fight.ReportLearned(User, new CombatLogLine().AddCombatant(User).AddText(" recalls about ").AddCombatant(Creature).AddText(": " + Answer));
        }
    }
}
