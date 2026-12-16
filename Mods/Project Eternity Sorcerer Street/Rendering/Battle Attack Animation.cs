using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>One animation shown for an attack: which creature's card it plays on, and the death animation that follows it when the creature dies.</summary>
    public sealed class BattleAttackAnimation
    {
        public readonly BattleCreatureInfo TargetCreature;
        public readonly string AnimationPath;
        public readonly string DeathAnimationPath;

        public BattleAttackAnimation(BattleCreatureInfo TargetCreature, string AnimationPath)
            : this(TargetCreature, AnimationPath, null)
        {
        }

        public BattleAttackAnimation(BattleCreatureInfo TargetCreature, string AnimationPath, string DeathAnimationPath)
        {
            this.TargetCreature = TargetCreature;
            this.AnimationPath = AnimationPath;
            this.DeathAnimationPath = DeathAnimationPath;
        }

        // The animations of the hit, before any damage is taken. Whether the attacked creature dies is known only once the damage is taken.
        public static List<BattleAttackAnimation> GetAttackAnimations(BattleCreatureInfo Attacker, BattleCreatureInfo Defender, SorcererStreetBattleContext Context)
        {
            List<BattleAttackAnimation> ListAttackAnimation = new List<BattleAttackAnimation>();
            BattleAttackResultAnimation.AddResultAnimations(ListAttackAnimation, Attacker, Defender, Context);
            if (Defender.DamageReceived > 0 || !BattleAttackResultAnimation.WasAttackDefended(Attacker))
            {
                bool TargetDefends = Defender == Context.DefenderCreature;
                ListAttackAnimation.Add(new BattleAttackAnimation(Defender, Attacker.GetAttackAnimationPath(TargetDefends, out _)));
            }

            return ListAttackAnimation;
        }

        // The animations once the damage is taken: the reflection and the reflected hit, then the attacker's confusion.
        public static List<BattleAttackAnimation> GetDamageAnimations(BattleCreatureInfo Attacker, BattleCreatureInfo Defender, SorcererStreetBattleContext Context)
        {
            List<BattleAttackAnimation> ListDamageAnimation = new List<BattleAttackAnimation>();
            if (Attacker.DamageReflectedByOpponent > 0)
            {
                ListDamageAnimation.Add(new BattleAttackAnimation(Defender, BattleAttackResultAnimation.DefenseAnimationPath));
                ListDamageAnimation.Add(GetCardAttackAnimation(Attacker, Attacker, Context));
            }

            if (Attacker.ConfusionDamage > 0)
            {
                ListDamageAnimation.Add(GetCardAttackAnimation(Attacker, Attacker, Context));
            }

            return ListDamageAnimation;
        }

        // The attacked creature defeated by the hit keeps the death animation chosen by the attack.
        public static void MarkDefenderDeath(BattleCreatureInfo Attacker, BattleCreatureInfo Defender, SorcererStreetBattleContext Context)
        {
            if (Defender.FinalHP > 0)
            {
                return;
            }

            Attacker.GetAttackAnimationPath(Defender == Context.DefenderCreature, out string DeathAnimationPath);
            if (DeathAnimationPath != null)
            {
                Defender.PendingCardDeathAnimationPath = DeathAnimationPath;
            }
        }

        private static BattleAttackAnimation GetCardAttackAnimation(BattleCreatureInfo Attacker, BattleCreatureInfo AttackTarget, SorcererStreetBattleContext Context)
        {
            bool TargetDefends = AttackTarget == Context.DefenderCreature;
            string AnimationPath = Attacker.GetAttackAnimationPath(TargetDefends, out string DeathAnimationPath);
            return new BattleAttackAnimation(AttackTarget, AnimationPath, DeathAnimationPath);
        }
    }
}
