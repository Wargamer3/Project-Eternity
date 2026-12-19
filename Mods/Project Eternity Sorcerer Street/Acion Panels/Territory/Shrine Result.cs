namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ShrineResult
    {
        public readonly Player Recipient;
        public readonly string Message;

        public ShrineResult(Player Recipient, string Message)
        {
            this.Recipient = Recipient;
            this.Message = Message;
        }
    }
}
