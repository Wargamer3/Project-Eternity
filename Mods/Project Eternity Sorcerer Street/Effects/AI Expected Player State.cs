namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIExpectedPlayerState
    {
        private readonly Player TargetPlayer;
        private readonly Player.PlayerAbilities StartingAbilities;
        private Player.PlayerAbilities ExpectedAbilities;

        public bool HasChangedAbilities
        {
            get
            {
                return ExpectedAbilities != null;
            }
        }

        public AIExpectedPlayerState(Player TargetPlayer)
        {
            this.TargetPlayer = TargetPlayer;
            StartingAbilities = TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
        }

        public Player.PlayerAbilities GetAbilitiesForEditing()
        {
            if (ExpectedAbilities == null)
            {
                ExpectedAbilities = new Player.PlayerAbilities(StartingAbilities);
            }

            return ExpectedAbilities;
        }

        public decimal GetRollGoldValue(AIMovementForecast TargetMovementForecast, Player SpellUser)
        {
            Player.PlayerAbilities CurrentAbilities = TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            decimal RollGoldValue = TargetMovementForecast.GetExpectedRollValue(ExpectedAbilities) - TargetMovementForecast.GetExpectedRollValue(CurrentAbilities);
            if (TargetPlayer.TeamIndex != SpellUser.TeamIndex)
            {
                return -RollGoldValue;
            }

            return RollGoldValue;
        }

        public decimal GetCurrentEnchantRollGoldValue(AIMovementForecast TargetMovementForecast)
        {
            Player.PlayerAbilities CurrentAbilities = TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);

            return TargetMovementForecast.GetExpectedRollValue(CurrentAbilities) - TargetMovementForecast.GetExpectedRollValue(StartingAbilities);
        }
    }
}
