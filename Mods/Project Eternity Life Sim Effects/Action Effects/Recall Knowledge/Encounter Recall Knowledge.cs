using System.Collections.Generic;
using ProjectEternity.Core;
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
                OfferQuestions(Fight, User, Capability, Creature, Offer.QuestionsLeft - 1);
                if (User.Combat.RepeatedFreeAction != null)
                {
                    User.Combat.RepeatedFreeAction.Open(User);
                }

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

            RepeatedFreeAction RepeatedAction = User.Combat.RepeatedFreeAction;
            User.Combat.SpendEncounterActions(Cost);
            if (Offer != null && RepeatedAction != null)
            {
                RepeatedAction.Use(User);
            }

            RecallKnowledgeCheck KnowledgeCheck = Rules.GetEasiestCheck(User, Creature, ItemBonus);
            if (Rules.IsAssured())
            {
                User.Combat.SpendOncePerRound(Capability.RelativePath, Fight.Round);
                User.Combat.AssuredChecks.Choose(KnowledgeCheck.SkillPath);
            }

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
            int KnowledgeModifier = KnowledgeCheck.Modifier + CircumstanceBonus + User.Combat.RecallKnowledgeBonus;
            StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(User, Creature, KnowledgeCheck.SkillPath, Natural, KnowledgeModifier,
                KnowledgeCheck.CircumstancePenalty, KnowledgeCheck.DifficultyClass + Attempts.GetDifficultyAdjustment(), RollNames.RecallKnowledge);
            User.ActiveSpells.EndSpellsForAction(RollNames.GetRecallKnowledge(KnowledgeCheck.SkillPath));
            if (Attempts.IsMistaken())
            {
                Degree = StrikeDegree.Failure;
            }

            KnowledgeTraining Training = User.Combat.KnowledgeTraining;
            if (Degree == StrikeDegree.CriticalFailure && Training.AvoidsLoreMistakes && KnowledgeTraining.IsLore(KnowledgeCheck.SkillPath))
            {
                Degree = StrikeDegree.Failure;
            }

            switch (Degree)
            {
                case StrikeDegree.CriticalSuccess:
                    Attempts.NoteSuccess();
                    TellAnswer(Fight, User, Creature, Question, CreatureFacts.GetAnswer(Creature, Question));
                    OfferQuestions(Fight, User, Capability, Creature, Training.GetCriticalQuestions(User, KnowledgeCheck.SkillPath));
                    break;

                case StrikeDegree.Success:
                    Attempts.NoteSuccess();
                    TellAnswer(Fight, User, Creature, Question, CreatureFacts.GetAnswer(Creature, Question));
                    break;

                case StrikeDegree.Failure:
                    Attempts.NoteFailure();
                    if ((Training.RecallsDoubtfully || Training.ListDoubtfulSkillPath.Contains(KnowledgeCheck.SkillPath)) && !Attempts.IsMistaken())
                    {
                        TellAnswer(Fight, User, Creature, Question, GetDoubtfulAnswer(Creature, Question));
                    }
                    else
                    {
                        Fight.ReportLearned(User, new CombatLogLine().AddCombatant(User).AddText(" recalls nothing about ").AddCombatant(Creature).AddText("."));
                    }
                    break;

                default:
                    Attempts.NoteMistake();
                    TellAnswer(Fight, User, Creature, Question, CreatureFacts.GetFalseAnswer(Creature, Question));
                    break;
            }

            // What the traits and feats of the user do once it knows how well it did, as what a hunter tells its allies about its prey.
            TraitMoment.PlayCheck(Fight, Creature, LifeSimRequirement.AfterRecallKnowledgeRequirementName, new CheckEvent(User, CheckEvent.CheckKinds.Skill, KnowledgeCheck.SkillPath, Degree));
        }

        // The questions left of a critical success, while there is something left to ask.
        private static void OfferQuestions(Skirmish Fight, PlayerCharacter User, CharacterCapability Capability, PlayerCharacter Creature, int QuestionCount)
        {
            if (QuestionCount > 0 && GetQuestions(Fight, User, Creature).Count > 0)
            {
                User.Combat.OfferFreeAction(new FreeActionOffer(Capability.RelativePath, Creature, QuestionCount));
            }
        }

        // The true answer and a false one, in an order that tells nothing.
        private static string GetDoubtfulAnswer(PlayerCharacter Creature, EncounterKnowledge.Questions Question)
        {
            string FirstAnswer = CreatureFacts.GetAnswer(Creature, Question);
            string SecondAnswer = CreatureFacts.GetFalseAnswer(Creature, Question);
            if (RandomHelper.Next(2) == 0)
            {
                string TrueAnswer = FirstAnswer;
                FirstAnswer = SecondAnswer;
                SecondAnswer = TrueAnswer;
            }

            return "either " + FirstAnswer + " Or " + SecondAnswer;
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
