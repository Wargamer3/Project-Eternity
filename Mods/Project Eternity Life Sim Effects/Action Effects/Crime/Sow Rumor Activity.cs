using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hours someone spends to spread a rumor in a town.
    public sealed class SowRumorActivity : TimedActivity
    {
        private const string ActionName = "Sow Rumor";
        private const string SkillName = "Deception";
        private const double WeekHours = 168d;
        private const double MonthHours = 720d;

        private readonly int Difficulty;

        public SowRumorActivity(double TalkHours, int Difficulty)
            : base("Spreading a rumor", TalkHours)
        {
            this.Difficulty = Difficulty;
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return TownLife.GetTownAround(Character) >= 0;
        }

        public override void Complete(PlayerCharacter Character)
        {
            TownLaw TownOpinion = TownLife.Book.Towns[TownLife.GetTownAround(Character)].Law;
            string News;
            switch (FightRoll.RollCheck(Character, null, CheckEvent.CheckKinds.Skill, SkillName, RandomHelper.Next(20) + 1, Character.Combat.GetSkillCheckModifier(SkillName),
                Character.Combat.CircumstancePenalty(SkillName), Difficulty, ActionName))
            {
                case StrikeDegree.CriticalSuccess:
                    TownOpinion.RumorBonus = 2;
                    TownOpinion.RumorHours = MonthHours;
                    News = "Your rumor spreads like wildfire.";
                    break;

                case StrikeDegree.Success:
                    TownOpinion.RumorBonus = 1;
                    TownOpinion.RumorHours = WeekHours;
                    News = "Your rumor makes the rounds.";
                    break;

                case StrikeDegree.CriticalFailure:
                    TownOpinion.RumorBonus = -1;
                    TownOpinion.RumorHours = WeekHours;
                    News = "Everyone hears that you spread lies.";
                    break;

                default:
                    News = "Nobody repeats your rumor.";
                    break;
            }

            Character.Logs.AddLog(News);
            TownLife.ShowMessage(Character, News);
        }
    }
}
