namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class MovementDirectionChoice : ActionPanelSpellChoice
    {
        private readonly int PlayerIndex;
        private readonly int DiceValue;

        public MovementDirectionChoice(SorcererStreetMap Map, Player Player, int PlayerIndex, int DiceValue)
            : base(Map, Player, "Choose movement direction", 2, false)
        {
            this.PlayerIndex = PlayerIndex;
            this.DiceValue = DiceValue;
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            if (ChoiceIndex == 0)
            {
                return "Forward";
            }

            return "Backward";
        }

        protected override void Choose(int ChoiceIndex)
        {
            AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, PlayerIndex, DiceValue, ChoiceIndex == 1));
        }
    }
}
