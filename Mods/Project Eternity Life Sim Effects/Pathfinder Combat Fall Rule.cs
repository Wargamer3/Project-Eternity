using System;
using ProjectEternity.Core;
using System.Runtime.CompilerServices;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PathfinderCombatFallRule : CombatFallRule
    {
        [ModuleInitializer]
        internal static void Register()
        {
            CombatFallRule.Active = new PathfinderCombatFallRule();
        }

        public override void ApplyLanding(PlayerCharacter Character, float FallFeet, float JumpHeightFeet, float WaterDepthFeet, float WallAdjacentFeet, JumpLandingProtection Protection,
            FallArrest Arrest)
        {
            if (Character.Combat.Dead || (Protection != null && Protection.ProtectsLanding(FallFeet, JumpHeightFeet)))
            {
                return;
            }
            float EffectiveFeet = MathF.Round(FallFeet - WallAdjacentFeet - Math.Min(20f, WaterDepthFeet), 2);
            if (EffectiveFeet <= 5f)
            {
                return;
            }

            Skirmish Fight = Character.Combat.CombatEncounter.Fight;
            if (Arrest.CanArrest && ArrestsFall(Character, Arrest.Difficulty, Fight))
            {
                return;
            }

            int Damage = Convert.ToInt32(MathF.Floor(Math.Min(1500f, EffectiveFeet) * .5f)) * Arrest.DamageMultiplier;
            Damage = LifeSimCombatOperations.GetDamageAfterResistance(Character, "Bludgeoning", Damage);
            Damage = LifeSimCombatOperations.ApplyHurt(Character, Damage);
            if (Damage <= 0)
            {
                return;
            }
            Character.Combat.Prone = true;
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Character).AddText(" takes ").AddNumber(Damage).AddText(" bludgeoning damage from the fall and lands ").AddCondition("prone").AddText("."));
        }

        // A creature with a fly Speed and its reaction can arrest its fall: an Acrobatics check against the DC, which spends the reaction. On a success it takes no damage.
        private static bool ArrestsFall(PlayerCharacter Character, int Difficulty, Skirmish Fight)
        {
            if (OverworldEncounter.GetFlySpeedFeet(Character) <= 0 || Character.Combat.ReactionLeft <= 0 || Character.Combat.LosesReaction())
            {
                return false;
            }

            Character.Combat.ReactionLeft--;
            StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, Character.Combat.GetAcrobaticsModifier(), 0, Difficulty);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Character).AddText(" attempts to ").AddAction("Arrest a Fall").AddText(": ").AddDegree(Degree).AddText("."));
            return Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
        }
    }
}
