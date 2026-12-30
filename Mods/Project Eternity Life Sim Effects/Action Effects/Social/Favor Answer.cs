namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What someone answers to a request, a threat or a lie.
    public sealed class FavorAnswer
    {
        public readonly bool IsAgreed;
        // How long they go along with it.
        public readonly double Hours;
        // What the speaker's log says after the name of the person.
        public readonly string Text;

        public FavorAnswer(bool IsAgreed, double Hours, string Text)
        {
            this.IsAgreed = IsAgreed;
            this.Hours = Hours;
            this.Text = Text;
        }
    }
}
