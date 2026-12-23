namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a photo shows: an idea for the inventions (those from PhotoIdea.FirstScoop up are scoops), a monster or a person, each its number or
    /// Photo.NoSubject.
    /// </summary>
    public class PhotoSubject
    {
        public readonly int IdeaNumber;
        public readonly int MonsterNumber;
        public readonly int PersonNumber;

        public PhotoSubject(int IdeaNumber, int MonsterNumber, int PersonNumber)
        {
            this.IdeaNumber = IdeaNumber;
            this.MonsterNumber = MonsterNumber;
            this.PersonNumber = PersonNumber;
        }

        public bool HasIdea()
        {
            return IdeaNumber > 0;
        }

        public bool IsScoop()
        {
            return IdeaNumber >= PhotoIdea.FirstScoop;
        }
    }
}
