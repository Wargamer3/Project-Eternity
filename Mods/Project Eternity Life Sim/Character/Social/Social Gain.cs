namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a degree of success with an action also does to the attitude of the listener, as a lie told with charm.
    public sealed class SocialGain
    {
        public readonly string ActionName;
        public readonly StrikeDegree Degree;
        public readonly int Steps;

        public SocialGain(string ActionName, StrikeDegree Degree, int Steps)
        {
            this.ActionName = ActionName;
            this.Degree = Degree;
            this.Steps = Steps;
        }
    }
}
