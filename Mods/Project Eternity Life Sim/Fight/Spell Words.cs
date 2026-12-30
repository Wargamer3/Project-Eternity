namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The words a spell carries between two characters, as a talk: they are less lonely for it, and they get closer.
    public sealed class SpellWords
    {
        public readonly int SocialRelief;
        // What is left of their need for company at best.
        public readonly int LeastLeft;
        // How much closer they get, from 0 to 100. A talk face to face gives 8.
        public readonly int Closeness;

        public SpellWords(int SocialRelief, int LeastLeft, int Closeness)
        {
            this.SocialRelief = SocialRelief;
            this.LeastLeft = LeastLeft;
            this.Closeness = Closeness;
        }

        public void Exchange(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            if (Speaker == Listener)
            {
                return;
            }

            LifeNeedCare.Ease(Speaker, LifeNeeds.Social, SocialRelief, LeastLeft);
            LifeNeedCare.Ease(Listener, LifeNeeds.Social, SocialRelief, LeastLeft);
            Social.Talk(Speaker.RelationshipWith(Listener), Closeness);
            Social.Talk(Listener.RelationshipWith(Speaker), Closeness);
            Speaker.Logs.AddLog(Speaker.Name + " talks with " + Listener.Name + ".");
        }
    }
}
