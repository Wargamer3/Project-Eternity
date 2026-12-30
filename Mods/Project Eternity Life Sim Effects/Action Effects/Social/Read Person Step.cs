using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user guesses who the person in front of them is. A failure still tells their work, and a critical one something wrong.
    public sealed class ReadPersonStep : ConversationStep
    {
        private const int TalkBonus = 1;

        private readonly string SkillPath;
        private readonly int Difficulty;
        private readonly double Seconds;

        public ReadPersonStep(Conversation Talk, string SkillPath, int Difficulty, double Seconds)
            : base(ReadPersonEffect.ActionName, Talk, Seconds)
        {
            this.SkillPath = SkillPath;
            this.Difficulty = Difficulty;
            this.Seconds = Seconds;
        }

        protected override void Conclude()
        {
            PlayerCharacter Person = Talk.Listener;
            Owner.Combat.RememberedCreatures.Remember(ReadPersonEffect.ActionName, Person, double.MaxValue);
            StrikeDegree Degree = FightRoll.RollCheck(Owner, null, CheckEvent.CheckKinds.Skill, SkillPath, RandomHelper.Next(20) + 1, Owner.Combat.GetSkillCheckModifier(SkillPath) + TalkBonus,
                Owner.Combat.CircumstancePenalty(SkillPath), Difficulty, ReadPersonEffect.ActionName);
            TownPerson Resident = WorkSchedule.GetPerson(Person);
            string News = Person.Name + ": " + TownPerson.GetJobName(GetGuessedJob(Resident, Degree));
            if (Degree >= StrikeDegree.Success)
            {
                News = Person.Name + ": " + WorkSchedule.GetDutyLabel(Resident, WorkSchedule.GetHour(Owner)) + GetHomeText(Resident);
            }

            if (Degree == StrikeDegree.CriticalSuccess)
            {
                News += GetPastText(Person);
            }

            Owner.Logs.AddLog(News + ".");
            TownLife.ShowMessage(Owner, News + ".");
        }

        private static TownPerson.Jobs GetGuessedJob(TownPerson Resident, StrikeDegree Degree)
        {
            if (Degree != StrikeDegree.CriticalFailure)
            {
                return Resident.Job;
            }

            int WrongIndex = (TownPerson.ListJobOrder.IndexOf(Resident.Job) + 1 + RandomHelper.Next(TownPerson.ListJobOrder.Count - 1)) % TownPerson.ListJobOrder.Count;
            return TownPerson.ListJobOrder[WrongIndex];
        }

        private static string GetHomeText(TownPerson Resident)
        {
            string Text = string.Empty;
            if (Resident.Town >= 0)
            {
                Text = ", lives in " + TownLife.Book.Towns[Resident.Town].Name;
            }

            BuildingZone Home = WorldStream.Lots.Find(Resident.HomeLotId);
            if (Home != null)
            {
                Text += ", " + Home.Name;
            }

            return Text;
        }

        private static string GetPastText(PlayerCharacter Person)
        {
            string Text = string.Empty;
            if (Person.Background.Name.Length > 0)
            {
                Text += ", " + Person.Background.Name;
            }

            if (Person.Deity.Name.Length > 0)
            {
                Text += ", prays to " + Person.Deity.Name;
            }

            return Text;
        }

        protected override AutomatedAction Copy()
        {
            return new ReadPersonStep(Talk, SkillPath, Difficulty, Seconds);
        }
    }
}
