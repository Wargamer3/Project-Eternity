namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One check a creature compares to the DC of each of several creatures, as Stealth against the Perception DC of each observer: its misfortune is applied when
    /// it is first compared, and the creatures of the fight are asked about its worst degree once every DC is compared.
    /// </summary>
    public sealed class CheckAgainstEachDC
    {
        private readonly PlayerCharacter Creature;
        private readonly CheckEvent.CheckKinds Kind;
        private readonly string SkillName;
        // The action the check is for, as Hide. Empty for none.
        private readonly string ActionName;
        private int Natural;
        private bool IsRolled;
        // The creature doesn't roll it (AssuredChecks).
        private bool IsAssured;
        private StrikeDegree WorstDegree;

        public CheckAgainstEachDC(PlayerCharacter Creature, CheckEvent.CheckKinds Kind, string SkillName, int Natural)
            : this(Creature, Kind, SkillName, Natural, string.Empty)
        {
        }

        public CheckAgainstEachDC(PlayerCharacter Creature, CheckEvent.CheckKinds Kind, string SkillName, int Natural, string ActionName)
        {
            this.Creature = Creature;
            this.Kind = Kind;
            this.SkillName = SkillName;
            this.ActionName = ActionName;
            this.Natural = Natural;
            WorstDegree = StrikeDegree.CriticalSuccess;
        }

        // Rolls the check the first time it is compared, its misfortune applied, then returns the natural it kept.
        public int RollNatural()
        {
            if (!IsRolled)
            {
                Natural = FightRoll.RollCheckNatural(Creature, CheckEvent.GetRollName(Kind, SkillName), Natural);
                IsRolled = true;
            }

            return Natural;
        }

        // The degree of the check against one DC. The first one decides whether the check is rolled.
        public StrikeDegree GetDegree(int Bonus, int Penalty, int DC)
        {
            AssuredChecks SureChecks = Creature.Combat.AssuredChecks;
            if (!IsRolled && Kind == CheckEvent.CheckKinds.Skill && SureChecks.IsUsedFor(SkillName, Bonus, Penalty, DC))
            {
                SureChecks.Take(SkillName);
                IsAssured = true;
                IsRolled = true;
            }

            if (IsAssured)
            {
                return SureChecks.GetDegree(SkillName, DC);
            }

            return PracticeMath.Degree(RollNatural(), Bonus, Penalty, DC);
        }

        // True when a reaction of the creature rolls the check again after this comparison failed: it is compared again, and the next DCs to the new roll.
        public bool RerollsFailure(StrikeDegree Degree)
        {
            if (IsAssured)
            {
                return false;
            }

            DefensiveRollChoice OwnReroll = FightRoll.RerollFailedCheck(new CheckEvent(Creature, Kind, SkillName, Degree), Natural);
            if (OwnReroll == null)
            {
                return false;
            }

            Natural = OwnReroll.SelectedNatural;
            return true;
        }

        public void NoteDegree(StrikeDegree Degree)
        {
            if (Degree < WorstDegree)
            {
                WorstDegree = Degree;
            }
        }

        // Once every DC is compared, the creatures are asked about the check's worst degree. A check compared to no DC wasn't rolled.
        public void OfferResult()
        {
            if (IsRolled)
            {
                FightRoll.OfferCheckResult(new CheckEvent(Creature, Kind, SkillName, WorstDegree, ActionName));
            }
        }
    }
}
