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
        private StrikeDegree BestDegree;
        // The last DC it was compared to.
        private int LastDifficultyClass;
        private int LastBonus;
        private int LastPenalty;
        // The status bonus a reaction gave the check, for every DC.
        private int AddedStatusBonus;
        // The number that stands for the roll, with the proficiency bonus alone (DefensiveRollChoice). 0 for a rolled check.
        private int SureNatural;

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
            BestDegree = StrikeDegree.CriticalFailure;
        }

        // Rolls the check the first time it is compared, its misfortune applied, then returns the natural it kept.
        public int RollNatural()
        {
            if (!IsRolled)
            {
                Natural = FightRoll.RollCheckNatural(Creature, CheckEvent.GetRollName(Kind, SkillName), Natural, ActionName);
                IsRolled = true;
            }

            return Natural;
        }

        // The degree of the check against one DC. The first one decides whether the check is rolled.
        public StrikeDegree GetDegree(int Bonus, int Penalty, int DC)
        {
            Bonus += AddedStatusBonus;
            LastDifficultyClass = DC;
            LastBonus = Bonus;
            LastPenalty = Penalty;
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

            if (SureNatural > 0)
            {
                return PracticeMath.Degree(SureNatural, SureChecks.GetBonus(SkillName), 0, DC);
            }

            return FightRoll.GetCheckDegree(Creature, CheckEvent.GetRollName(Kind, SkillName), RollNatural(), Bonus, Penalty, DC);
        }

        // True when a reaction of the creature rolls the check again after this comparison failed: it is compared again, and the next DCs to the new roll.
        public bool RerollsFailure(StrikeDegree Degree)
        {
            if (IsAssured || SureNatural > 0)
            {
                return false;
            }

            CheckEvent FailedCheck = new CheckEvent(Creature, Kind, SkillName, Degree, ActionName);
            FailedCheck.DifficultyClass = LastDifficultyClass;
            FailedCheck.Natural = Natural;
            FailedCheck.Bonus = LastBonus;
            FailedCheck.Penalty = LastPenalty;
            DefensiveRollChoice OwnReroll = FightRoll.RerollFailedCheck(FailedCheck, Natural);
            if (OwnReroll == null)
            {
                return false;
            }

            Natural = OwnReroll.SelectedNatural;
            SureNatural = OwnReroll.SureNatural;
            AddedStatusBonus += OwnReroll.GetAddedStatusBonus(Creature, CheckEvent.GetRollName(Kind, SkillName));
            return true;
        }

        public void NoteDegree(StrikeDegree Degree)
        {
            if (Degree < WorstDegree)
            {
                WorstDegree = Degree;
            }

            if (Degree > BestDegree)
            {
                BestDegree = Degree;
            }
        }

        // Once every DC is compared, the creatures are asked about the check's worst degree. A check compared to no DC wasn't rolled.
        public void OfferResult()
        {
            if (IsRolled)
            {
                CheckEvent ComparedCheck = new CheckEvent(Creature, Kind, SkillName, WorstDegree, ActionName);
                ComparedCheck.BestDegree = BestDegree;
                FightRoll.OfferCheckResult(ComparedCheck);
            }
        }
    }
}
