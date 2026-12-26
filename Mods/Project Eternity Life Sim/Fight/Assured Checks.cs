using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The skills whose simple uses a creature never misses: instead of rolling a check with one, it can take 10 and its proficiency bonus, without any other bonus or penalty.
    // A player says so before the check. The AI does it when that succeeds and the roll would go worse on average.
    public sealed class AssuredChecks
    {
        // What stands for the roll.
        public const int TakenNatural = 10;

        private readonly PlayerCharacter Creature;
        private readonly List<string> ListSkillPath;
        // The skill whose next check isn't rolled. Empty for none.
        private string ChosenSkillPath;

        public AssuredChecks(PlayerCharacter Creature)
        {
            this.Creature = Creature;
            ListSkillPath = new List<string>();
            ChosenSkillPath = string.Empty;
        }

        // Before the traits and feats of the creature say again which skills it has. What it said about its next check holds.
        public void Clear()
        {
            ListSkillPath.Clear();
        }

        public void Add(string SkillPath)
        {
            if (!ListSkillPath.Contains(SkillPath))
            {
                ListSkillPath.Add(SkillPath);
            }
        }

        public List<string> GetSkillPaths()
        {
            return new List<string>(ListSkillPath);
        }

        // The next check with the skill isn't rolled.
        public void Choose(string SkillPath)
        {
            ChosenSkillPath = SkillPath;
        }

        public bool IsChosen(string SkillPath)
        {
            return SkillPath.Length > 0 && ChosenSkillPath == SkillPath;
        }

        // The check was made, or its turn is over.
        public void Forget()
        {
            ChosenSkillPath = string.Empty;
        }

        // The proficiency bonus alone.
        public int GetBonus(string SkillPath)
        {
            Proficiency.ProficiencyRanks Rank = Creature.Combat.GetSkillRank(SkillPath);
            if (Rank == Proficiency.ProficiencyRanks.None)
            {
                return 0;
            }

            return Creature.Level + PracticeMath.RankBonus(Rank);
        }

        public StrikeDegree GetDegree(string SkillPath, int DC)
        {
            return PracticeMath.Degree(TakenNatural, GetBonus(SkillPath), 0, DC);
        }

        // True when the check, which would be rolled with the bonus and the penalty, isn't. A misfortune has it rolled all the same.
        public bool IsUsedFor(string SkillPath, int Bonus, int Penalty, int DC)
        {
            if (FightRoll.HasMisfortune(Creature, SkillPath))
            {
                return false;
            }

            return IsChosen(SkillPath) || (OverworldEncounter.GetManualUser(Creature) == null && IsBetterAI(SkillPath, Bonus, Penalty, DC));
        }

        public bool IsBetterAI(string SkillPath, int Bonus, int Penalty, int DC)
        {
            if (!ListSkillPath.Contains(SkillPath))
            {
                return false;
            }

            StrikeDegree SureDegree = GetDegree(SkillPath, DC);
            if (SureDegree < StrikeDegree.Success)
            {
                return false;
            }

            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.AddRoll(Bonus, Penalty, DC);
            int RolledWorth = 0;
            foreach (StrikeDegree RolledDegree in Enum.GetValues<StrikeDegree>())
            {
                RolledWorth += Odds.GetNaturals(RolledDegree) * GetWorth(RolledDegree);
            }

            return RolledWorth < AIDegreeOdds.NaturalCount * GetWorth(SureDegree);
        }

        private static int GetWorth(StrikeDegree Degree)
        {
            switch (Degree)
            {
                case StrikeDegree.CriticalSuccess:
                    return 3;

                case StrikeDegree.Success:
                    return 2;

                case StrikeDegree.Failure:
                    return 1;

                default:
                    return 0;
            }
        }

        // The creature takes the sure result, which its log tells.
        public void Take(string SkillPath)
        {
            Forget();
            CombatLogLine SureLine = new CombatLogLine().AddCombatant(Creature).AddText(" doesn't roll ").AddAction(SkillPath).AddText(": a sure ");
            FightRoll.ReportFortune(Creature, SureLine.AddNumber(TakenNatural + GetBonus(SkillPath)).AddText("."));
        }
    }
}
