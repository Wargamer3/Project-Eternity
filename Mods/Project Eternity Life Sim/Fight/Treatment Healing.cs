namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Hit Points a treatment gives back to a patient on the degree of its check.
    public sealed class TreatmentHealing
    {
        public readonly string When;
        public readonly DamageExpression HitPoints;
        // The patient loses the wounded condition too.
        public readonly bool ClosesWounds;

        public TreatmentHealing(string When, DamageExpression HitPoints, bool ClosesWounds)
        {
            this.When = When;
            this.HitPoints = HitPoints;
            this.ClosesWounds = ClosesWounds;
        }
    }
}
