namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action a spell that lasts gives its user: a spell it can cast without a slot, and the capability that casts it, offered in the encounter while the granting spell lasts.
    public sealed class GrantedSpellAction
    {
        public readonly string SpellPath;
        public readonly string CapabilityPath;
        // Casting it ends the spell that grants it.
        public readonly bool EndsSpellWhenCast;
        // The copy of the capability for the spell user. Null until it is offered.
        public CharacterCapability Capability;

        public GrantedSpellAction(string SpellPath, string CapabilityPath, bool EndsSpellWhenCast)
        {
            this.SpellPath = SpellPath;
            this.CapabilityPath = CapabilityPath;
            this.EndsSpellWhenCast = EndsSpellWhenCast;
        }
    }
}
