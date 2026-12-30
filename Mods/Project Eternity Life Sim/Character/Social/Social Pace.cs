namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How fast someone gets through an action that takes a conversation, such as Coerce.
    public sealed class SocialPace
    {
        public readonly string ActionName;
        // The share of the usual time it takes them. 0 for none at all.
        public readonly int TimePercent;
        // After a failure they talk for the usual time and check again.
        public readonly bool TriesAgain;
        // The skill the check must be made with. Empty for any.
        public readonly string SkillPath;

        public SocialPace(string ActionName, int TimePercent, bool TriesAgain, string SkillPath)
        {
            this.ActionName = ActionName;
            this.TimePercent = TimePercent;
            this.TriesAgain = TriesAgain;
            this.SkillPath = SkillPath;
        }
    }
}
