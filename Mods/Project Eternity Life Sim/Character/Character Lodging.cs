namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The home whose people let the character come and go for some time, by the id of its lot.
    public sealed class CharacterLodging
    {
        private readonly PlayerCharacter Character;
        private int LotId;
        private double EndHour;

        public CharacterLodging(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public void Receive(int LotId, double Hours)
        {
            this.LotId = LotId;
            EndHour = Character.SimHour + Hours;
        }

        public bool IsWelcomeAt(int LotId)
        {
            return this.LotId == LotId && Character.SimHour < EndHour;
        }

        public bool HasHost()
        {
            return Character.SimHour < EndHour;
        }
    }
}
