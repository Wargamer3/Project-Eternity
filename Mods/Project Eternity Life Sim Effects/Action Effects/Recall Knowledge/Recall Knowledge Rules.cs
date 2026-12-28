using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which check a character makes to recall what it knows about a creature: the easiest one among the skills that tell about the traits of the creature, and its Lores named
    // after one of them. Any of the skills tells about a creature none of them covers, and some characters use one of their skills on any creature.
    public sealed class RecallKnowledgeRules
    {
        private const string LoreSuffix = " Lore";
        private const string UncommonTrait = "Uncommon";
        private const string RareTrait = "Rare";
        private const string UniqueTrait = "Unique";
        private const int UncommonAdjustment = 2;
        private const int RareAdjustment = 5;
        private const int UniqueAdjustment = 10;

        private readonly List<KnowledgeSkill> ListSkill;
        // What the DC changes by with a Lore, which is narrower than a skill.
        private readonly int LoreAdjustment;
        // The only skills the attempt can use, whose check isn't rolled. Empty for a usual attempt.
        private readonly List<string> ListAssuredSkillPath;

        public RecallKnowledgeRules(List<KnowledgeSkill> ListSkill, int LoreAdjustment)
            : this(ListSkill, LoreAdjustment, new List<string>())
        {
        }

        // An attempt that costs nothing, once each round, with one of the skills the learner is sure of.
        public RecallKnowledgeRules(List<KnowledgeSkill> ListSkill, int LoreAdjustment, List<string> ListAssuredSkillPath)
        {
            this.ListSkill = ListSkill;
            this.LoreAdjustment = LoreAdjustment;
            this.ListAssuredSkillPath = ListAssuredSkillPath;
        }

        public bool IsAssured()
        {
            return ListAssuredSkillPath.Count > 0;
        }

        // True when one of the skills the attempt can use tells about the creature.
        public bool TellsAbout(PlayerCharacter Learner, PlayerCharacter Creature)
        {
            return GetChecks(Learner, Creature, 0).Count > 0;
        }

        // OfferedItemBonus: the item bonus of what offered the action, which counts over the one of the skill. 0 for none.
        public RecallKnowledgeCheck GetEasiestCheck(PlayerCharacter Learner, PlayerCharacter Creature, int OfferedItemBonus)
        {
            List<RecallKnowledgeCheck> ListCheck = GetChecks(Learner, Creature, OfferedItemBonus);
            RecallKnowledgeCheck EasiestCheck = ListCheck[0];
            foreach (RecallKnowledgeCheck AllowedCheck in ListCheck)
            {
                if (AllowedCheck.IsEasierThan(EasiestCheck))
                {
                    EasiestCheck = AllowedCheck;
                }
            }

            return EasiestCheck;
        }

        // The checks that tell about the creature.
        private List<RecallKnowledgeCheck> GetChecks(PlayerCharacter Learner, PlayerCharacter Creature, int OfferedItemBonus)
        {
            List<string> ListTraitName = GetTraitNames(Creature);
            int DifficultyClass = GetDifficultyClass(Creature, ListTraitName);
            List<RecallKnowledgeCheck> ListCheck = new List<RecallKnowledgeCheck>();
            foreach (KnowledgeSkill ListedSkill in ListSkill)
            {
                if (ListedSkill.CoversAny(ListTraitName))
                {
                    AddChecks(ListCheck, Learner, ListedSkill.SkillPath, OfferedItemBonus, DifficultyClass);
                }
            }

            foreach (string LorePath in GetLorePaths(Learner, ListTraitName))
            {
                ListCheck.Add(CreateCheck(Learner, LorePath, OfferedItemBonus, DifficultyClass + LoreAdjustment));
            }

            foreach (TraitKnowledge LearnedKnowledge in Learner.Combat.KnowledgeTraining.GetTraitKnowledge(ListTraitName))
            {
                int LoweredRarity = Math.Max(0, GetRarityAdjustment(ListTraitName) - LearnedKnowledge.RarityReduction);
                ListCheck.Add(CreateCheck(Learner, LearnedKnowledge.SkillPath, OfferedItemBonus, CounteractRules.GetLevelDifficulty(Creature.Level) + LoweredRarity + LoreAdjustment));
            }

            if (ListCheck.Count == 0)
            {
                foreach (KnowledgeSkill ListedSkill in ListSkill)
                {
                    AddChecks(ListCheck, Learner, ListedSkill.SkillPath, OfferedItemBonus, DifficultyClass);
                }
            }

            foreach (string AnyCreatureSkillPath in Learner.Combat.ListAnyCreatureKnowledgeSkillPath)
            {
                ListCheck.Add(CreateCheck(Learner, AnyCreatureSkillPath, OfferedItemBonus, DifficultyClass));
            }

            if (IsAssured())
            {
                for (int C = ListCheck.Count - 1; C >= 0; C--)
                {
                    if (!ListAssuredSkillPath.Contains(ListCheck[C].SkillPath))
                    {
                        ListCheck.RemoveAt(C);
                    }
                }
            }

            return ListCheck;
        }

        // The check with the skill, and those with the skills the learner uses instead of it.
        private static void AddChecks(List<RecallKnowledgeCheck> ListCheck, PlayerCharacter Learner, string SkillPath, int OfferedItemBonus, int DifficultyClass)
        {
            ListCheck.Add(CreateCheck(Learner, SkillPath, OfferedItemBonus, DifficultyClass));
            foreach (string SubstitutePath in Learner.Combat.GetSubstituteSkills(SkillPath))
            {
                ListCheck.Add(CreateCheck(Learner, SubstitutePath, OfferedItemBonus, DifficultyClass));
            }
        }

        private static RecallKnowledgeCheck CreateCheck(PlayerCharacter Learner, string SkillPath, int OfferedItemBonus, int DifficultyClass)
        {
            int AddedItemBonus = Math.Max(0, OfferedItemBonus - Learner.GetProficiencyItemBonus(SkillPath));
            List<string> ListCheckName = new List<string>();
            ListCheckName.Add(RollNames.RecallKnowledge);
            ListCheckName.Add(RollNames.GetRecallKnowledge(SkillPath));
            int AddedBonus = AddedItemBonus + Learner.ActiveSpells.GetExtraSkillBonus(SkillPath, ListCheckName);
            return new RecallKnowledgeCheck(SkillPath, Learner.Combat.GetSkillCheckModifier(SkillPath) + AddedBonus, Learner.Combat.CircumstancePenalty(SkillPath), DifficultyClass);
        }

        // The Lores the learner is trained in that are named after a trait of the creature, such as Dragon Lore.
        private static List<string> GetLorePaths(PlayerCharacter Learner, List<string> ListTraitName)
        {
            List<string> ListLorePath = new List<string>();
            foreach (KeyValuePair<string, ProficiencyLink> KnownProficiency in Learner.DicProficiencyLevelByName)
            {
                bool IsTrainedLore = KnownProficiency.Value.LinkedProficiency.Category == Proficiency.ProficiencyCategories.Lore
                    && KnownProficiency.Value.ProficiencyRank > Proficiency.ProficiencyRanks.None && KnownProficiency.Key.EndsWith(LoreSuffix);
                if (IsTrainedLore && ListTraitName.Contains(KnownProficiency.Key.Substring(0, KnownProficiency.Key.Length - LoreSuffix.Length)))
                {
                    ListLorePath.Add(KnownProficiency.Key);
                }
            }

            foreach (string GivenPath in Learner.ActiveSpells.GetGivenSkillPaths())
            {
                bool IsAdded = GivenPath.EndsWith(LoreSuffix) && !ListLorePath.Contains(GivenPath);
                if (IsAdded && ListTraitName.Contains(GivenPath.Substring(0, GivenPath.Length - LoreSuffix.Length)))
                {
                    ListLorePath.Add(GivenPath);
                }
            }

            return ListLorePath;
        }

        // The DC of the level of the creature, higher for one of an uncommon kind.
        private static int GetDifficultyClass(PlayerCharacter Creature, List<string> ListTraitName)
        {
            return CounteractRules.GetLevelDifficulty(Creature.Level) + GetRarityAdjustment(ListTraitName);
        }

        private static int GetRarityAdjustment(List<string> ListTraitName)
        {
            if (ListTraitName.Contains(UniqueTrait))
            {
                return UniqueAdjustment;
            }

            if (ListTraitName.Contains(RareTrait))
            {
                return RareAdjustment;
            }

            if (ListTraitName.Contains(UncommonTrait))
            {
                return UncommonAdjustment;
            }

            return 0;
        }

        // The names of the traits of the creature: those of its stat block, or those of the ancestry and heritage of a character.
        private static List<string> GetTraitNames(PlayerCharacter Creature)
        {
            List<string> ListTraitName = new List<string>();
            ListTraitName.Add(Creature.Combat.CreatureTrait);
            foreach (Trait CreatureTrait in Creature.Combat.ListCombatTrait)
            {
                ListTraitName.Add(SaveEffect.GetTraitName(CreatureTrait.AssetPath));
            }

            AddTraitNames(ListTraitName, Creature.Ancestry.ListTraitsRelativePath);
            foreach (CharacterHeritage OwnHeritage in Creature.GetHeritages())
            {
                AddTraitNames(ListTraitName, OwnHeritage.ListTraitsRelativePath);
            }

            return ListTraitName;
        }

        private static void AddTraitNames(List<string> ListTraitName, List<string> ListTraitPath)
        {
            foreach (string TraitPath in ListTraitPath)
            {
                ListTraitName.Add(SaveEffect.GetTraitName(TraitPath.Replace('\\', '/')));
            }
        }
    }
}
