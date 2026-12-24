using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shield the spell user raises as part of a spell: the one it holds or a spell put before it, or the one of a spell it casts for it, as the shield cantrip.
    public sealed class SpellShieldRaise
    {
        public bool RaisesOwnShield;
        public CastableSpell ShieldSpell;

        public bool IsRequested()
        {
            return RaisesOwnShield || ShieldSpell != null;
        }

        public void Clear()
        {
            RaisesOwnShield = false;
            ShieldSpell = null;
        }

        // Raises the shield, without an action. The cast of the spell of the shield comes back, for what follows to wait for it, and null when there is none.
        public EncounterSpellCast Raise(Skirmish Fight, PlayerCharacter SpellUser)
        {
            if (ShieldSpell == null)
            {
                ShieldBlock.Raise(SpellUser);
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" raises a shield."));
                return null;
            }

            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            EncounterSpellCast ShieldCast = null;
            if (ShieldSpell.CanCast())
            {
                ShieldCast = ShieldSpell.Cast(Fight, SpellUser, 0, RandomHelper.Next(20) + 1);
            }

            SpellCasts.EndNestedCast();
            return ShieldCast;
        }
    }
}
