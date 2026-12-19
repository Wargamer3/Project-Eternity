namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An active ability a body's class gives it in a match: its own copy of the capability and its cooldown.
    public sealed class ArenaAbility
    {
        public readonly CharacterCapability Capability;
        public readonly double CooldownSeconds;
        public double CooldownRemaining;

        public ArenaAbility(CharacterCapability Capability, double CooldownSeconds)
        {
            this.Capability = Capability;
            this.CooldownSeconds = CooldownSeconds;
            CooldownRemaining = 0d;
        }

        public bool IsReady()
        {
            return CooldownRemaining <= 0d;
        }

        public void StartCooldown()
        {
            CooldownRemaining = CooldownSeconds;
        }

        public void AdvanceCooldown(double Seconds)
        {
            if (CooldownRemaining > 0d)
            {
                CooldownRemaining -= Seconds;
            }
        }
    }
}
