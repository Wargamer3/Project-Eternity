namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What someone agreed to do for someone else, by the name of the AI behavior that does it, as Accompany, and the hour they are free again.
    public sealed class CharacterAgreement
    {
        private readonly PlayerCharacter Character;
        private string BehaviorName;
        private double EndHour;
        // Null while the character owes nothing.
        public PlayerCharacter Asker;
        // Whoever followed someone can be far from home when they are free again.
        public bool HasFollowed;

        public CharacterAgreement(PlayerCharacter Character)
        {
            this.Character = Character;
            BehaviorName = string.Empty;
        }

        public void Agree(PlayerCharacter Asker, string BehaviorName, double Hours)
        {
            this.Asker = Asker;
            this.BehaviorName = BehaviorName;
            EndHour = Character.SimHour + Hours;
            HasFollowed = true;
        }

        public bool IsBoundTo(string BehaviorName)
        {
            return IsBoundToAnything() && this.BehaviorName == BehaviorName;
        }

        public bool IsBoundToAnything()
        {
            return Asker != null && Character.SimHour < EndHour;
        }

        public bool IsOwedTo(PlayerCharacter Asker)
        {
            return IsBoundToAnything() && this.Asker == Asker;
        }

        public void End()
        {
            Asker = null;
            BehaviorName = string.Empty;
        }
    }
}
