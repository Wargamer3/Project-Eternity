namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much of its way a climbing body has done at a moment of its motion, from 0 to 1: up, along the ground, and around.
    public sealed class ClimbMoment
    {
        public readonly float Seconds;
        public readonly float UpShare;
        public readonly float LevelShare;
        public readonly float TurnShare;

        public ClimbMoment(float Seconds, float UpShare, float LevelShare, float TurnShare)
        {
            this.Seconds = Seconds;
            this.UpShare = UpShare;
            this.LevelShare = LevelShare;
            this.TurnShare = TurnShare;
        }

        public static ClimbMoment Between(ClimbMoment Previous, ClimbMoment Next, float Seconds)
        {
            float Share = (Seconds - Previous.Seconds) / (Next.Seconds - Previous.Seconds);
            float UpShare = Previous.UpShare + (Next.UpShare - Previous.UpShare) * Share;
            float LevelShare = Previous.LevelShare + (Next.LevelShare - Previous.LevelShare) * Share;
            float TurnShare = Previous.TurnShare + (Next.TurnShare - Previous.TurnShare) * Share;
            return new ClimbMoment(Seconds, UpShare, LevelShare, TurnShare);
        }
    }
}
