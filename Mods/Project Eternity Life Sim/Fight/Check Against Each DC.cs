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
        private int Natural;
        private bool IsRolled;
        private StrikeDegree WorstDegree;

        public CheckAgainstEachDC(PlayerCharacter Creature, CheckEvent.CheckKinds Kind, string SkillName, int Natural)
        {
            this.Creature = Creature;
            this.Kind = Kind;
            this.SkillName = SkillName;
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

        // True when a reaction of the creature rolls the check again after this comparison failed: it is compared again, and the next DCs to the new roll.
        public bool RerollsFailure(StrikeDegree Degree)
        {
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
                FightRoll.OfferCheckResult(new CheckEvent(Creature, Kind, SkillName, WorstDegree));
            }
        }
    }
}
