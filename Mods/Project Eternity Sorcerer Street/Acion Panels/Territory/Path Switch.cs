namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelPathSwitch : ActionPanelSpellChoice
    {
        private const int KeepChoice = 0;
        private const int ChangeChoice = 1;

        private readonly int ActivePlayerIndex;
        private readonly Player ActivePlayer;
        private int AIChoiceIndex;

        public ActionPanelPathSwitch(SorcererStreetMap Map, int ActivePlayerIndex)
            : base(Map, Map.ListPlayer[ActivePlayerIndex], "Stopped at a path switch.", 2, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
            if (ActivePlayer.IsAIControlled())
            {
                ChoosePathForAI();
            }
        }

        private void ChoosePathForAI()
        {
            bool OpensSecondExit = Map.PathSwitches.OpensSecondExit;
            decimal CurrentPathValue = GetNextRollValueForAI();
            Map.PathSwitches.OpensSecondExit = !OpensSecondExit;
            decimal OtherPathValue = GetNextRollValueForAI();
            Map.PathSwitches.OpensSecondExit = OpensSecondExit;

            AIChoiceIndex = KeepChoice;
            if (OtherPathValue > CurrentPathValue)
            {
                AIChoiceIndex = ChangeChoice;
            }
        }

        private decimal GetNextRollValueForAI()
        {
            AIMovementForecast Forecast = new AIMovementForecast(Map, ActivePlayerIndex);
            return Forecast.GetExpectedRollValue(ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant));
        }

        protected override int GetPreferredChoiceIndex()
        {
            return AIChoiceIndex;
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            if (ChoiceIndex == ChangeChoice)
            {
                return "Switch the path";
            }

            return "Leave it as is";
        }

        protected override void Choose(int ChoiceIndex)
        {
            bool OpensSecondExit = Map.PathSwitches.OpensSecondExit;
            if (ChoiceIndex == ChangeChoice)
            {
                OpensSecondExit = !OpensSecondExit;
                SorcererStreetAudio.PlayRouteChanged(Map);
            }

            Map.PathSwitches.SetOpenExit(OpensSecondExit);
            AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
        }
    }
}
