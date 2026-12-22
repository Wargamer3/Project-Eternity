using System.Collections.Generic;
using Microsoft.Xna.Framework;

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
            float ReachFeet = Attack.FarRange / PracticeMath.FeetToMeters;
            if (Attack.WeaponType != Weapon.WeaponTypes.Range)
            {
                return Target.GetMeleeReachError(Attacker, ReachFeet + Attacker.Combat.ReachBonusFeet);
            }

            return Target.GetRangedReachError(Fight, Attacker, PracticeMath.MaximumRangeUnits(ReachFeet, Attacker.Combat.FarShot));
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

            if (Attack.WeaponType == Weapon.WeaponTypes.Range && Attack.Reload > 0 && !Attacker.Combat.Loaded)
            {
                return "Not loaded.";
            }

            return GetReachError(Fight, Attacker, Target, Attack);
        }

        /// <summary>
        /// The attacker Strikes the section with the weapon, spending the actions: it rolls the attack against the section's AC and deals the section its damage.
        /// </summary>
        public static void Strike(Skirmish Fight, PlayerCharacter Attacker, BarrierSectionTarget Target, Weapon Attack, int Natural, int ActionCost)
        {
            SpellBarrier StruckBarrier = Target.Barrier;
            BarrierSection Section = Target.Section;
            SpellBarrierForm Form = StruckBarrier.Form;
            Attacker.Combat.SpendStealthyEncounterActions(ActionCost, false);
            Fight.Awareness.RevealActing(Fight, Attacker);
            float Distance = Vector3.Distance(StruckBarrier.ToBarrierFrame(Attacker.Position, CombatFrame.FrameOf(Attacker)), Section.GetCenter());
            ObjectStrike SectionStrike = new ObjectStrike(Attacker, Attack, Distance);
            if (SectionStrike.RollAttack(Fight, StruckBarrier.SourceSpell.CastSpell.Name, StruckBarrier.ArmorClass, Natural))
            {
                int Damage = StruckBarrier.DamageSection(Section, SectionStrike.RollDamage(Form.ImmuneToCriticalHits, Form.ImmuneToPrecision));
                StruckBarrier.ReportSectionDamage(Fight, Section, Damage);
            }

            ApplyStruckMoment(Fight, Attacker, StruckBarrier);
        }

        // The spell of the barrier acts on the creature that struck it, as a wall of mirrors that makes it feel the pain of its own blow.
        private static void ApplyStruckMoment(Skirmish Fight, PlayerCharacter Attacker, SpellBarrier StruckBarrier)
        {
            ActiveSpell SourceSpell = StruckBarrier.SourceSpell;
            SourceSpell.SourceCastableSpell.ApplyMoment(Fight, SourceSpell, Attacker, LifeSimRequirement.BarrierStruckRequirementName, true);
        }
    }
}
