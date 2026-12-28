using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A Strike against a section of a spell's barrier, as a creature breaking a wall of stone (ObjectStrike), against the section's AC. The section takes the damage
    /// through its immunities, its weakness and its Hardness, and falls at 0 Hit Points. The spell of the barrier acts on the attacker at the Barrier Struck moment,
    /// as a wall of mirrors that hurts it.
    /// </summary>
    public static class BarrierStrike
    {
        // The sections with Hit Points of the barriers of the fight that the attacker reaches with the weapon.
        public static List<BarrierSectionTarget> GetTargets(Skirmish Fight, PlayerCharacter Attacker, Weapon Attack)
        {
            List<BarrierSectionTarget> ListTarget = new List<BarrierSectionTarget>();
            foreach (SpellBarrier StandingBarrier in Fight.GetSpellBarriers())
            {
                if (!StandingBarrier.Form.HasHitPoints)
                {
                    continue;
                }

                foreach (BarrierSection Section in StandingBarrier.ListSection)
                {
                    BarrierSectionTarget Target = new BarrierSectionTarget(StandingBarrier, Section);
                    if (!Section.IsDestroyed && GetReachError(Fight, Attacker, Target, Attack).Length == 0)
                    {
                        ListTarget.Add(Target);
                    }
                }
            }

            return ListTarget;
        }

        // Why the attacker can't reach the section with the weapon, empty when it can: a melee weapon reaches the foot of the section, a ranged one its middle
        // within its range, along a line nothing stops.
        private static string GetReachError(Skirmish Fight, PlayerCharacter Attacker, BarrierSectionTarget Target, Weapon Attack)
        {
            if (Attack.WeaponType != Weapon.WeaponTypes.Range)
            {
                return Target.GetMeleeReachError(Attacker, MeleeReach.GetFeet(Attacker, Attack));
            }

            return Target.GetRangedReachError(Fight, Attacker, PracticeMath.MaximumRangeUnits(Attack.FarRange / PracticeMath.FeetToMeters, Attacker.Combat.FarShot));
        }

        // Why the attacker can't Strike the section with the weapon now, empty when it can.
        public static string GetStrikeError(Skirmish Fight, PlayerCharacter Attacker, BarrierSectionTarget Target, Weapon Attack, int ActionCost)
        {
            if (Target.Section.IsDestroyed)
            {
                return "The section has fallen.";
            }

            if (Attacker.Combat.ActionsLeft < ActionCost)
            {
                return "No actions left.";
            }

            if (Attacker.Combat.IsRestrained())
            {
                return "Cannot Strike while restrained.";
            }

            if (!Attacker.Combat.AllowsStrike(Attack))
            {
                return "This Strike is unavailable in your current stance.";
            }

            if (Attack.WeaponType == Weapon.WeaponTypes.Range && !Attack.Load.IsReady())
            {
                return "Not loaded.";
            }

            return GetReachError(Fight, Attacker, Target, Attack);
        }

        /// <summary>The attacker Strikes the section with the weapon, spending the actions.</summary>
        public static void Strike(Skirmish Fight, PlayerCharacter Attacker, BarrierSectionTarget Target, Weapon Attack, int Natural, int ActionCost)
        {
            Attacker.Combat.SpendStealthyEncounterActions(ActionCost, false);
            CreatureAction StrikeAction = CreatureAction.CreateStrike(Fight, Attacker, null, Attack, CreatureAction.Scopes.Whole);
            Fight.StartAction(StrikeAction, new EncounterBarrierStrike(Fight, Attacker, Target, Attack, Natural));
        }

        // Rolls the attack against the section's AC and deals the section its damage, once the cost of the Strike is paid.
        public static void StrikeSection(Skirmish Fight, PlayerCharacter Attacker, BarrierSectionTarget Target, Weapon Attack, int Natural)
        {
            SpellBarrier StruckBarrier = Target.Barrier;
            BarrierSection Section = Target.Section;
            SpellBarrierForm Form = StruckBarrier.Form;
            Fight.Awareness.RevealActing(Fight, Attacker);
            float Distance = Vector3.Distance(StruckBarrier.ToBarrierFrame(Attacker.Position, CombatFrame.FrameOf(Attacker)), Section.GetCenter());
            StrikeChoice Choice = new StrikeChoice();
            ObjectStrike SectionStrike = new ObjectStrike(Fight, Attacker, Attack, Choice, Distance);
            bool HitsSection = SectionStrike.RollAttack(StruckBarrier.SourceSpell.CastSpell.Name, StruckBarrier.ArmorClass, Natural);
            if (HitsSection)
            {
                Dictionary<string, int> DicDamageByType = SectionStrike.RollDamage(Form.ImmuneToCriticalHits, Form.ImmuneToPrecision);
                int Damage = StruckBarrier.DamageSection(Section, DicDamageByType, 0, SectionStrike.GetIgnoredHardness());
                StruckBarrier.ReportSectionDamage(Fight, Section, Damage);
            }

            if (WeaponThrow.IsThrow(Attacker, Attack, Choice))
            {
                Attacker.Combat.CombatEncounter.ThrowAtPoint(Attacker, Attack, Section.GetCenter(), StruckBarrier.Frame, HitsSection);
            }

            ApplyStruckMoment(Fight, Attacker, StruckBarrier);
            IllusionExamination.Examine(Fight, Attacker, StruckBarrier.SourceSpell, RandomHelper.Next(20) + 1);
        }

        // The spell of the barrier acts on the creature that struck it, as a wall of mirrors that makes it feel the pain of its own blow.
        private static void ApplyStruckMoment(Skirmish Fight, PlayerCharacter Attacker, SpellBarrier StruckBarrier)
        {
            ActiveSpell SourceSpell = StruckBarrier.SourceSpell;
            SourceSpell.SourceCastableSpell.ApplyMoment(Fight, SourceSpell, Attacker, LifeSimRequirement.BarrierStruckRequirementName, true);
        }
    }
}
