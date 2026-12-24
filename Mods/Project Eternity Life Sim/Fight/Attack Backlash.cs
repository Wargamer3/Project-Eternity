namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a reaction spell deals to an attacker whose attack roll ends at a degree or worse, as force that lashes out at a creature fate turned against its own blow.
    public sealed class AttackBacklash
    {
        public readonly PlayerCharacter SpellUser;
        public readonly StrikeDegree MaxDegree;
        public readonly DamagePacket Damage;

        public AttackBacklash(PlayerCharacter SpellUser, StrikeDegree MaxDegree, DamagePacket Damage)
        {
            this.SpellUser = SpellUser;
            this.MaxDegree = MaxDegree;
            this.Damage = Damage;
        }

        // Deals the damage, against the attacker's resistances, when its attack ended at the degree or worse.
        public void Apply(Skirmish Fight, PlayerCharacter Attacker, StrikeDegree Degree)
        {
            if (Degree > MaxDegree || Attacker.CurrentHP <= 0)
            {
                return;
            }

            int Amount = FightRoll.ApplyResistance(Attacker, Damage.Type, FightRoll.PacketAmount(Damage, 0, false), Spellcast.CreateAutomaticDamageRoll());
            Amount = Fight.Hurt(Attacker, Amount, false, SpellUser);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Attacker).AddText(" took ").AddNumber(Amount).AddText(" " + Damage.Type.ToLowerInvariant() + " damage from ")
                .AddCombatant(SpellUser).AddText("'s spell, ").AddNumber(Attacker.CurrentHP).AddText(" HP left."));
        }
    }
}
