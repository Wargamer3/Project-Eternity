namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TwoDiceMutator : SorcererStreetMutator
    {
        public TwoDiceMutator()
            : base("Two Dice", "Players roll two dice and move by their sum.")
        {
        }

        public override void AddToMap(SorcererStreetMap Map)
        {
            Map.NormalDiceCount = 2;
        }
    }
}
