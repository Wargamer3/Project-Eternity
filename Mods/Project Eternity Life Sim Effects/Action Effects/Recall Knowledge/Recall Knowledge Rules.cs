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

        public RecallKnowledgeRules(List<KnowledgeSkill> ListSkill, int LoreAdjustment)
        {
            this.ListSkill = ListSkill;
            this.LoreAdjustment = LoreAdjustment;
        }

        // OfferedItemBonus: the item bonus of what offered the action, which counts over the one of the skill. 0 for none.
        public RecallKnowledgeCheck GetEasiestCheck(PlayerCharacter Learner, PlayerCharacter Creature, int OfferedItemBonus)
        {
            List<string> ListTraitName = GetTraitNames(Creature);
            int DifficultyClass = GetDifficultyClass(Creature, ListTraitName);
            List<RecallKnowledgeCheck> ListCheck = new List<RecallKnowledgeCheck>();
            foreach (KnowledgeSkill ListedSkill in ListSkill)
            {
                if (ListedSkill.CoversAny(ListTraitName))
                {
                    ListCheck.Add(CreateCheck(Learner, ListedSkill.SkillPath, OfferedItemBonus, DifficultyClass));
                }
            }

            foreach (string LorePath in GetLorePaths(Learner, ListTraitName))
            {
                ListCheck.Add(CreateCheck(Learner, LorePath, OfferedItemBonus, DifficultyClass + LoreAdjustment));
            }

            if (ListCheck.Count == 0)
            {
                foreach (KnowledgeSkill ListedSkill in ListSkill)
                {
                    ListCheck.Add(CreateCheck(Learner, ListedSkill.SkillPath, OfferedItemBonus, DifficultyClass));
                }
            }

            foreach (string AnyCreatureSkillPath in Learner.Combat.ListAnyCreatureKnowledgeSkillPath)
            {
                ListCheck.Add(CreateCheck(Learner, AnyCreatureSkillPath, OfferedItemBonus, DifficultyClass));
            }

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

        private static RecallKnowledgeCheck CreateCheck(PlayerCharacter Learner, string SkillPath, int OfferedItemBonus, int DifficultyClass)
        {
            int AddedItemBonus = Math.Max(0, OfferedItemBonus - Learner.GetProficiencyItemBonus(SkillPath));
            List<string> ListCheckName = new List<string>();
            ListCheckName.Add(RollNames.RecallKnowledge);
            int AddedBonus = AddedItemBonus + Learner.ActiveSpells.GetExtraSkillBonus(SkillPath, ListCheckName);
            return new RecallKnowledgeCheck(SkillPath, GetSkillModifier(Learner, SkillPath) + AddedBonus, Learner.Combat.CircumstancePenalty(SkillPath), DifficultyClass);
        }

        // A character that isn't trained in the skill still adds the attribute of the skill.
        private static int GetSkillModifier(PlayerCharacter Learner, string SkillPath)
        {
            if (Learner.DicProficiencyLevelByName.TryGetValue(SkillPath, out ProficiencyLink Training) && Training.ProficiencyRank > Proficiency.ProficiencyRanks.None)
            {
                return Learner.Combat.GetSkillCheckModifier(SkillPath);
            }

            int Modifier = Learner.GetProficiencyItemBonus(SkillPath) + Learner.ActiveSpells.GetSkillBonus(SkillPath);
            int StatusPenalty = Learner.Combat.StatusPenalty(SkillPath);
            foreach (PlayerCharacter.CharacterStats SkillAttribute in LifeSimCharacterParams.DicProficiencyByPath[SkillPath].ListStatModifier)
            {
                Modifier += Learner.GetAttributeModifier(SkillAttribute);
                StatusPenalty = Math.Max(StatusPenalty, Learner.Combat.StatusPenalty(SkillAttribute.ToString()));
            }

            return Modifier - StatusPenalty;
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

            return ListLorePath;
        }

        // The DC of the level of the creature, higher for one of an uncommon kind.
        private static int GetDifficultyClass(PlayerCharacter Creature, List<string> ListTraitName)
        {
            int DifficultyClass = CounteractRules.GetLevelDifficulty(Creature.Level);
            if (ListTraitName.Contains(UniqueTrait))
            {
                return DifficultyClass + UniqueAdjustment;
            }

            if (ListTraitName.Contains(RareTrait))
            {
                return DifficultyClass + RareAdjustment;
            }

            if (ListTraitName.Contains(UncommonTrait))
            {
                return DifficultyClass + UncommonAdjustment;
            }

            return DifficultyClass;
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
            if (Creature.Heritage != null)
            {
                AddTraitNames(ListTraitName, Creature.Heritage.ListTraitsRelativePath);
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
