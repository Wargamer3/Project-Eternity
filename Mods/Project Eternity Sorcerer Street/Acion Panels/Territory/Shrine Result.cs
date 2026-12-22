namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ShrineResult
    {
        public readonly Player Recipient;
        public readonly SystemMessage Message;

        public ShrineResult(Player Recipient, SystemMessage Message)
        {
            this.Recipient = Recipient;
            this.Message = Message;
        }
    }
}
