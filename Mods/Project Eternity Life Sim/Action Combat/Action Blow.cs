using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a blow of an action fight does to a creature it touches. A dodge avoids it and a guard raised in time turns it aside. Otherwise it is rolled as a Strike, without a multiple attack
    /// penalty: a guard takes a part of its damage, and one the armor stops still hurts a little, except on a critical failure.
    /// </summary>
    public static class ActionBlow
    {
        // The part of the average damage of the attack a guard holds, with a weapon and with a shield, which adds its Hardness.
        private const double WeaponGuardShare = .5d;
        private const double ShieldGuardShare = .6d;
        // The part of it that goes through the armor when the attack fails.
        private const double GlancingShare = .25d;
        // How wide a guard protects the body in front of it.
        private const float GuardDegrees = 150f;
        private const double ParriedStaggerSeconds = 1.1d;
        private const double StaggerSeconds = .55d;
        private const double ShakeSeconds = .25d;
        // A blow that takes this part of the Hit Points staggers the creature, as a critical one does.
        private const double HeavyBlowShare = .2d;
        // The same for a creature larger than the one that strikes it, which goes on through the lighter ones.
        private const double LargerBodyHeavyBlowShare = .4d;
        // The shock of a blow: that of the lightest one, and how much the part of the Hit Points it takes adds to it.
        private const float LightShock = .4f;
        private const float ShockPerHitPointShare = 2f;
        // What the one who deals it feels of it.
        private const float StrikerShockShare = .6f;

        public static void Land(OverworldEncounter Encounter, ActionFighter Attacker, ActionFighter Defender, Weapon AttackWeapon, StrikeChoice Choice)
        {
            PlayerCharacter Striker = Attacker.Combatant;
            PlayerCharacter Target = Defender.Combatant;
            if (Defender.IsEvading())
            {
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Target).AddText(" dodges ").AddCombatant(Striker).AddText("'s ").AddAction(AttackWeapon.Name).AddText("."));
                Encounter.Action.ShowHit(Target, "Dodge", ActionHitText.Kinds.Defense);
                return;
            }

            bool IsGuarded = Defender.IsGuarding && ActionArc.IsInFront(Target, Striker, GuardDegrees);
            if (IsGuarded && Defender.IsParrying())
            {
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Target).AddText(" parries ").AddCombatant(Striker).AddText("'s ").AddAction(AttackWeapon.Name).AddText("."));
                Encounter.Action.ShowHit(Target, "Parry", ActionHitText.Kinds.Defense);
                Target.Animation.MeetBlow(true);
                Attacker.Stagger(ParriedStaggerSeconds);
                return;
            }

            StrikeContext Context = Encounter.Fight.Strikes.PrepareActionBlow(Striker, Target, AttackWeapon, Choice);
            if (Context == null)
            {
                return;
            }

            int AverageDamage = Convert.ToInt32(SpellStrikeEstimate.GetAIHitDamage(Context.Roll));
            if (IsGuarded)
            {
                Context.Reactions.ListUsedReaction.Add(CreateGuard(Target, AverageDamage));
            }

            Defender.NoteStriker(Striker);
            int HitPointsBefore = Target.CurrentHP;
            EncounterStrike Strike = Encounter.Fight.Strikes.PlayActionBlow(Context);
            bool IsGlancing = !Strike.IsLost() && Context.Degree == StrikeDegree.Failure && Target.CurrentHP > 0;
            if (IsGlancing && !IsGuarded)
            {
                int GlancingDamage = Encounter.Fight.Hurt(Target, Math.Max(1, Convert.ToInt32(AverageDamage * GlancingShare)), Context.Nonlethal, Striker);
                BlowEffects.ShowGlance(Target);
                Encounter.Fight.Report(new CombatLogLine().AddText("The blow still deals ").AddNumber(GlancingDamage).AddText(" damage to ").AddCombatant(Target).AddText("."));
            }

            int DamageTaken = HitPointsBefore - Target.CurrentHP;
            if (DamageTaken > 0)
            {
                float Shock = Math.Min(1f, LightShock + ShockPerHitPointShare * DamageTaken / Target.MaxHP);
                Defender.TakeShock(Shock);
                Attacker.TakeShock(Shock * StrikerShockShare);
                Target.Animation.TakeBlow(ActionArc.GetYawTo(Striker, Target), Shock);
            }

            ShowResult(Encounter, Defender, Context, DamageTaken, IsGuarded);
        }

        private static void ShowResult(OverworldEncounter Encounter, ActionFighter Defender, StrikeContext Context, int DamageTaken, bool IsGuarded)
        {
            PlayerCharacter Target = Defender.Combatant;
            if (IsGuarded && Target.CurrentHP > 0)
            {
                Target.Animation.MeetBlow(false);
            }

            if (DamageTaken <= 0)
            {
                string Text = "Blocked";
                if (!IsGuarded)
                {
                    Text = "Miss";
                }

                Encounter.Action.ShowHit(Target, Text, ActionHitText.Kinds.Defense);
                return;
            }

            bool IsCritical = Context.Degree == StrikeDegree.CriticalSuccess && !IsGuarded;
            ActionHitText.Kinds Kind = ActionHitText.Kinds.Damage;
            if (IsCritical)
            {
                Kind = ActionHitText.Kinds.Critical;
            }
            else if (IsGuarded || Context.Degree == StrikeDegree.Failure)
            {
                Kind = ActionHitText.Kinds.Glancing;
            }

            Encounter.Action.ShowHit(Target, DamageTaken.ToString(), Kind);
            bool IsLarger = Target.CreatureSize.GetSpaceRadiusUnits() > Context.Attacker.CreatureSize.GetSpaceRadiusUnits();
            double StaggeringShare = HeavyBlowShare;
            if (IsLarger)
            {
                StaggeringShare = LargerBodyHeavyBlowShare;
            }

            // A player's spell isn't taken from its hands.
            bool KeepsCasting = Defender.Stage == ActionFighter.Stages.Perform && ActionCombat.IsPlayed(Target);
            // Nor is a companion held back as it runs after the player who flees: it takes the blow, and goes on.
            if (Target.CurrentHP <= 0 || IsGuarded || KeepsCasting || Encounter.Action.Team.IsCatchingUp(Target))
            {
                return;
            }

            if (IsCritical || DamageTaken >= Target.MaxHP * StaggeringShare)
            {
                Defender.TakeHeavyBlow(StaggerSeconds);
            }
            else if (!IsLarger && !ActionCombat.IsPlayed(Target))
            {
                Defender.Shake(ShakeSeconds);
            }
        }

        // The guard counts as a reaction to the attack, which costs nothing here: it lowers the damage and keeps the blow from being critical.
        private static TargetedAttackReaction CreateGuard(PlayerCharacter Target, int AverageDamage)
        {
            TargetedAttackReaction Guard = new TargetedAttackReaction("Guard", Target);
            Guard.LowersCriticalHit = true;
            if (ShieldBlock.HasShieldToRaise(Target))
            {
                Guard.DamageReduction = Convert.ToInt32(AverageDamage * ShieldGuardShare) + Target.Combat.BlockHardness;
            }
            else
            {
                Guard.DamageReduction = Convert.ToInt32(AverageDamage * WeaponGuardShare);
            }

            return Guard;
        }
    }
}
