using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Recognizing a spell as another creature casts it: a check with the skill of its tradition against the DC of its rank, harder for an uncommon one. A common spell of a rank low enough for
    /// the training of the creature is always recognized. The game shows every spell by its name, so what counts is a critical success, which helps the creature defend itself.
    /// </summary>
    public static class SpellRecognition
    {
        private const int UncommonAdjustment = 2;
        private const int RareAdjustment = 5;
        private const int UniqueAdjustment = 10;

        // The skill that tells about the magic of a tradition. Empty for another name.
        public static string GetTraditionSkill(string Tradition)
        {
            switch (Tradition)
            {
                case "Arcane":
                    return "Arcana";

                case "Divine":
                    return "Religion";

                case "Occult":
                    return "Occultism";

                case "Primal":
                    return "Nature";

                default:
                    return string.Empty;
            }
        }

        // A scroll or a spell of a rank is as hard to make out as a creature of the level that first casts it.
        public static int GetRankDifficulty(int Rank)
        {
            return CounteractRules.GetLevelDifficulty(Math.Max(1, Rank * 2 - 1));
        }

        public static int GetRarityAdjustment(Spell CastSpell)
        {
            if (SaveEffect.HasTraitName(CastSpell.ListTraitsRelativePath, "Unique"))
            {
                return UniqueAdjustment;
            }

            if (SaveEffect.HasTraitName(CastSpell.ListTraitsRelativePath, "Rare"))
            {
                return RareAdjustment;
            }

            if (SaveEffect.HasTraitName(CastSpell.ListTraitsRelativePath, "Uncommon"))
            {
                return UncommonAdjustment;
            }

            return 0;
        }

        public static int GetDifficulty(TriggeringSpell SeenSpell)
        {
            return GetRankDifficulty(SeenSpell.CastRank) + GetRarityAdjustment(SeenSpell.CastSpell);
        }

        // The circumstance penalty to a check at it: that of the watcher, or that of a creature that hides its gestures when it is worse.
        private static int GetPenalty(PlayerCharacter Watcher, string SkillPath, TriggeringSpell SeenSpell)
        {
            return Math.Max(Watcher.Combat.CircumstancePenalty(SkillPath), SeenSpell.SpellUser.Combat.SpellRecognitionPenalty);
        }

        public static int GetModifier(PlayerCharacter Watcher, string SkillPath)
        {
            return Watcher.Combat.GetSkillCheckModifier(SkillPath);
        }

        // The highest rank of the common spells the training always recognizes.
        private static int GetSureRank(Proficiency.ProficiencyRanks Rank)
        {
            switch (Rank)
            {
                case Proficiency.ProficiencyRanks.Legendary:
                    return 10;

                case Proficiency.ProficiencyRanks.Master:
                    return 6;

                case Proficiency.ProficiencyRanks.Expert:
                    return 4;

                case Proficiency.ProficiencyRanks.Trained:
                    return 2;

                default:
                    return 0;
            }
        }

        // Natural: the d20 of the check.
        public static StrikeDegree Recognize(PlayerCharacter Watcher, TriggeringSpell SeenSpell, int Natural)
        {
            string SkillPath = Watcher.Combat.GetUsableSkill(GetTraditionSkill(SeenSpell.Tradition));
            Proficiency.ProficiencyRanks Rank = Watcher.Combat.GetSkillRank(SkillPath);
            StrikeDegree Degree = FightRoll.RollCheck(Watcher, CheckEvent.CheckKinds.Skill, SkillPath, Natural, GetModifier(Watcher, SkillPath), GetPenalty(Watcher, SkillPath, SeenSpell),
                GetDifficulty(SeenSpell));
            if (Rank == Proficiency.ProficiencyRanks.None && Degree > StrikeDegree.Failure)
            {
                return StrikeDegree.Failure;
            }

            if (Degree < StrikeDegree.Success && GetRarityAdjustment(SeenSpell.CastSpell) == 0 && SeenSpell.CastRank <= GetSureRank(Rank))
            {
                return StrikeDegree.Success;
            }

            return Degree;
        }

        // How many of the 20 rolls are a critical success, for the AI.
        public static int CountAICriticalNaturals(PlayerCharacter Watcher, TriggeringSpell SeenSpell)
        {
            string SkillPath = Watcher.Combat.GetUsableSkill(GetTraditionSkill(SeenSpell.Tradition));
            if (Watcher.Combat.GetSkillRank(SkillPath) == Proficiency.ProficiencyRanks.None)
            {
                return 0;
            }

            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.AddRoll(GetModifier(Watcher, SkillPath), GetPenalty(Watcher, SkillPath, SeenSpell), GetDifficulty(SeenSpell));
            return Odds.GetNaturals(StrikeDegree.CriticalSuccess);
        }
    }
}
