namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A message the shrine result panel shows to the player it concerns.</summary>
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
