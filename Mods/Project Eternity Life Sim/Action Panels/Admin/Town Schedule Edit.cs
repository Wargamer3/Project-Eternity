namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Swaps a townsperson's job, work lot and shift between two settings. The town book saves them with the next world save.
    sealed class TownScheduleEdit : WorldEdit
    {
        readonly TownBook Book;
        readonly TownPerson Person;
        TownPerson.Jobs Job;
        int WorkLotId;
        float ShiftStart;
        float ShiftEnd;

        // Keeps the person's current schedule; change the person, then add the edit to the history.
        public TownScheduleEdit(TownPerson Person)
            : base("work schedule")
        {
            Book = TownLife.Book;
            this.Person = Person;
            Job = Person.Job;
            WorkLotId = Person.WorkLotId;
            ShiftStart = Person.ShiftStart;
            ShiftEnd = Person.ShiftEnd;
        }

        internal override bool Switch()
        {
            if (Book != TownLife.Book || Book.Find(Person.Id) != Person)
            {
                return false;
            }
            TownPerson.Jobs CurrentJob = Person.Job;
            int CurrentWorkLotId = Person.WorkLotId;
            float CurrentShiftStart = Person.ShiftStart;
            float CurrentShiftEnd = Person.ShiftEnd;
            Person.Job = Job;
            Person.WorkLotId = WorkLotId;
            Person.ShiftStart = ShiftStart;
            Person.ShiftEnd = ShiftEnd;
            Job = CurrentJob;
            WorkLotId = CurrentWorkLotId;
            ShiftStart = CurrentShiftStart;
            ShiftEnd = CurrentShiftEnd;
            return true;
        }
    }
}
