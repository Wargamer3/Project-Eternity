namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What one degree of success of a maneuver does to its target: a condition, and some damage on average.
    public sealed class ManeuverHarm
    {
        public readonly string ConditionName;
        public readonly int Damage;

        public ManeuverHarm(string ConditionName, int Damage)
        {
            this.ConditionName = ConditionName;
            this.Damage = Damage;
        }
    }
}
