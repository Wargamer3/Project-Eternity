namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One attack of an action fight: the clip the body plays, from where to when its blow lands, how long the body then takes to be free again, and how wide the blow goes in front of it.
    public sealed class ActionAttack
    {
        public readonly string ClipName;
        public readonly float StartSeconds;
        public readonly float ContactSeconds;
        public readonly float RecoverySeconds;
        public readonly float ArcDegrees;

        public ActionAttack(string ClipName, float StartSeconds, float ContactSeconds, float RecoverySeconds, float ArcDegrees)
        {
            this.ClipName = ClipName;
            this.StartSeconds = StartSeconds;
            this.ContactSeconds = ContactSeconds;
            this.RecoverySeconds = RecoverySeconds;
            this.ArcDegrees = ArcDegrees;
        }
    }
}
