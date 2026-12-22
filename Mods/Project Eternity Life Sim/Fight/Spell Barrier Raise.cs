namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A barrier the spell raises around a creature on the degree of its save, as a hedge prison around the creature that failed: the form of the barrier, and
    /// the Hit Points of each section on that degree, a share of the form's or its own. On the degree, the spell can also end at the start of its user's next turn,
    /// as a cage of hardened air a creature nearly escaped.
    /// </summary>
    public sealed class SpellBarrierRaise
    {
        public readonly string When;
        public readonly SpellBarrierForm Form;
        public readonly ActiveSpell LastingSpell;
        // The share, in percent, of the Hit Points each section has, as 50 for half. Applies to the form's own or to those given here.
        public readonly int HitPointsPercent;
        // The Hit Points of each section on the degree, and what they gain for each step the spell is heightened. 0 for the form's own.
        public readonly int HitPoints;
        public readonly int HitPointsPerHeighten;
        public readonly int HeightenSteps;
        public readonly bool EndsAtSpellUserTurnStart;

        public SpellBarrierRaise(string When, SpellBarrierForm Form, ActiveSpell LastingSpell, int HitPointsPercent, int HitPoints, int HitPointsPerHeighten, int HeightenSteps,
            bool EndsAtSpellUserTurnStart)
        {
            this.When = When;
            this.Form = Form;
            this.LastingSpell = LastingSpell;
            this.HitPointsPercent = HitPointsPercent;
            this.HitPoints = HitPoints;
            this.HitPointsPerHeighten = HitPointsPerHeighten;
            this.HeightenSteps = HeightenSteps;
            this.EndsAtSpellUserTurnStart = EndsAtSpellUserTurnStart;
        }

        // The Hit Points of each section of the barrier raised on this degree.
        public int GetSectionHitPoints()
        {
            int BaseHitPoints = Form.HitPoints + Form.HitPointsPerHeighten * HeightenSteps;
            if (HitPoints > 0)
            {
                BaseHitPoints = HitPoints + HitPointsPerHeighten * HeightenSteps;
            }

            return BaseHitPoints * HitPointsPercent / 100;
        }
    }
}
