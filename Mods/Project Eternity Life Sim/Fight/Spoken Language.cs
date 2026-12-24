namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Who understands what a creature says: everyone shares a common language but animals and mindless creatures, which speak none, and those that hear nothing.
    public static class SpokenLanguage
    {
        // The Intelligence modifier of an animal.
        private const int AnimalIntelligence = -4;
        private const string DeafenedName = "Deafened";

        public static bool IsUnderstood(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            return Speaker.INT > AnimalIntelligence && Listener.INT > AnimalIntelligence && Listener.Combat.FindCondition(DeafenedName) == null;
        }
    }
}
