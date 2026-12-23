using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The part of the damage of the creatures it affects that the user of a lasting spell takes instead, as a link between two lives: a set amount or half, of every hurt
    // or of the first each round. The user takes it as it is, without what would lessen it.
    public sealed class SpellDamageShare
    {
        public enum Shares : byte { Amount, Half }

        private readonly Shares Share;
        private readonly int Amount;
        private readonly bool OncePerRound;
        // The spell ends once the creature is farther from its user. 0 for no limit.
        private readonly int MaximumFeet;
        // The spell ends once its user or the creature is reduced to 0 Hit Points.
        public readonly bool EndsAtZeroHitPoints;

        public SpellDamageShare(Shares Share, int Amount, bool OncePerRound, int MaximumFeet, bool EndsAtZeroHitPoints)
        {
            this.Share = Share;
            this.Amount = Amount;
            this.OncePerRound = OncePerRound;
            this.MaximumFeet = MaximumFeet;
            this.EndsAtZeroHitPoints = EndsAtZeroHitPoints;
        }

        // True when a creature the spell affects went too far from its user.
        public bool IsBroken(ActiveSpell SourceSpell)
        {
            if (MaximumFeet <= 0)
            {
                return false;
            }

            foreach (PlayerCharacter LinkedCreature in SourceSpell.ListAffected)
            {
                if (CombatFrame.Distance(SourceSpell.SpellUser, LinkedCreature) > PracticeMath.ToUnits(MaximumFeet))
                {
                    return true;
                }
            }

            return false;
        }

        public void ShareHurt(ActiveSpell SourceSpell, HurtEvent Hurt, Skirmish Fight)
        {
            PlayerCharacter SpellUser = SourceSpell.SpellUser;
            int Damage = FightRoll.GetDamageAfterHardness(Hurt);
            if (Damage <= 0 || SpellUser.CurrentHP <= 0)
            {
                return;
            }

            if (OncePerRound && !Hurt.Target.Combat.SpendOncePerRound("Damage shared by " + SourceSpell.CastSpell.RelativePath, Fight.Round))
            {
                return;
            }

            int SharedDamage = Math.Min(Amount, Damage);
            if (Share == Shares.Half)
            {
                SharedDamage = Damage - Damage / 2;
            }

            Hurt.Damage -= SharedDamage;
            HurtEvent SharedHurt = new HurtEvent(SpellUser, null, SharedDamage, Hurt.Nonlethal, 1, 1, true, false);
            SharedHurt.IgnoredHardness = int.MaxValue;
            SharedHurt.IsShared = true;
            Fight.Hurt(SharedHurt);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" takes ").AddNumber(SharedDamage).AddText(" of ").AddCombatant(Hurt.Target)
                .AddText("'s damage through ").AddAction(SourceSpell.CastSpell.Name).AddText("."));
        }
    }
}
