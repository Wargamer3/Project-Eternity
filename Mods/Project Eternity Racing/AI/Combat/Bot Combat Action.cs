namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One way a bot may use its weapon: the fire or the alternate fire, with the mode's settings.
    /// Each evaluation keeps the action's score and best target. After use, the action waits its retry timer.
    /// </summary>
    public class BotCombatAction
    {
        public readonly bool IsAltFire;
        public readonly BotWeaponModeConstants ModeSettings;
        public float Score = 0f;
        /// <summary>
        /// The best target of the last evaluation, none for an untargeted mode or when no target was found.
        /// </summary>
        public BotTargetInfo Target = null;
        public float RetryTimer = 0f;

        public BotCombatAction(bool IsAltFire, BotWeaponModeConstants ModeSettings)
        {
            this.IsAltFire = IsAltFire;
            this.ModeSettings = ModeSettings;
        }
    }
}
