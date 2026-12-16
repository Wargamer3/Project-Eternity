namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>What a spell's effects would leave of the abilities of the player they target. Effects edit the abilities like they do when executed; the AI values the change.</summary>
    public sealed class AIExpectedPlayerState
    {
        private readonly Player TargetPlayer;
        // The player's abilities without any enchantment: a new enchantment replaces the current one.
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

        // What the spell user gains from the roll the target is expected to make with the changed abilities, compared with its roll today.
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

        // What the target's current enchantment is worth to it through its roll, compared with having none.
        public decimal GetCurrentEnchantRollGoldValue(AIMovementForecast TargetMovementForecast)
        {
            Player.PlayerAbilities CurrentAbilities = TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);

            return TargetMovementForecast.GetExpectedRollValue(CurrentAbilities) - TargetMovementForecast.GetExpectedRollValue(StartingAbilities);
        }
    }
}
