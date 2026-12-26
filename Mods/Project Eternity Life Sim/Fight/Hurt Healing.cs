using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Hit Points a creature regains right after a hurt it survived, as flames that heal the one they would have burnt down.
    public sealed class HurtHealing
    {
        private readonly int Amount;
        // The damage the hurt couldn't deal, because a reaction kept the creature above 0 Hit Points, is regained too.
        private readonly bool AddsAbsorbedDamage;
        private readonly HealingSource Source;

        public HurtHealing(int Amount, bool AddsAbsorbedDamage, HealingSource Source)
        {
            this.Amount = Amount;
            this.AddsAbsorbedDamage = AddsAbsorbedDamage;
            this.Source = Source;
        }

        public void Heal(HurtEvent TakenHurt, Skirmish Fight)
        {
            PlayerCharacter Target = TakenHurt.Target;
            int HealAmount = Amount;
            if (AddsAbsorbedDamage)
            {
                HealAmount += TakenHurt.AbsorbedDamage;
            }

            int HitPointsBefore = Target.CurrentHP;
            Fight.Spells.HealCreature(Target, HealingRules.GetRestoredHitPoints(Fight, Target, HealAmount, Source), false);
            MagicalHealingMemory.Note(Target, Source);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" regains ").AddNumber(Target.CurrentHP - HitPointsBefore).AddText(" HP from ")
                .AddAction(Source.SourceSpell.CastSpell.Name).AddText("."));
        }
    }
}
