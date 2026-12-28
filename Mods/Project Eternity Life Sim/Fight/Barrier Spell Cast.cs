using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell cast at a section of a spell's barrier, as one that disintegrates a wall of force: a spell attack rolls against the section's AC, with the
    /// multiple attack penalty, and a critical hit is a hit for a section immune to it; a barrier doesn't save, so a spell with a save deals it the damage of a
    /// failed one. The damage of the degree goes through the section's immunities, weakness and Hardness. Only damage acts on a section, and healing on a
    /// section of a living barrier, as a wall of flesh, which any healing spell can be cast at.
    /// </summary>
    public static class BarrierSpellCast
    {
        // The sections with Hit Points of the barriers of the fight the spell cast with these actions reaches: their foot by touch, their middle from afar along a
        // line nothing stops. A spell that only heals reaches the sections of living barriers only, and one for a look, as stone, those of that look.
        public static List<BarrierSectionTarget> GetTargets(Skirmish Fight, CastableSpell SpellToCast, int ActionsSpent)
        {
            PlayerCharacter SpellUser = SpellToCast.SpellUser;
            LifeSimSpellCastContext SpellCastContext = SpellToCast.Prepare(SpellToCast.GetCastRank(), ActionsSpent, null);
            int RangeFeet = SpellCastContext.RangeFeet;
            bool LivingOnly = !SpellCastContext.CanTargetBarrierSection;
            string OnlyLook = SpellCastContext.SectionLook;
            List<BarrierSectionTarget> ListTarget = new List<BarrierSectionTarget>();
            foreach (SpellBarrier StandingBarrier in Fight.GetSpellBarriers())
            {
                if (!StandingBarrier.Form.HasHitPoints || (LivingOnly && !StandingBarrier.Form.IsLiving) || (OnlyLook.Length > 0 && StandingBarrier.Form.Look != OnlyLook))
                {
                    continue;
                }

                foreach (BarrierSection Section in StandingBarrier.ListSection)
                {
                    BarrierSectionTarget Target = new BarrierSectionTarget(StandingBarrier, Section);
                    if (!Section.IsDestroyed && GetReachError(Fight, SpellUser, Target, RangeFeet).Length == 0)
                    {
                        ListTarget.Add(Target);
                    }
                }
            }

            return ListTarget;
        }

        // Why the spell user can't reach the section with a spell of the range given, empty when it can.
        public static string GetReachError(Skirmish Fight, PlayerCharacter SpellUser, BarrierSectionTarget Target, int RangeFeet)
        {
            if (RangeFeet <= 5)
            {
                return Target.GetMeleeReachError(SpellUser, 5f);
            }

            return Target.GetRangedReachError(Fight, SpellUser, PracticeMath.ToUnits(RangeFeet + .5f));
        }

        public static void CastAtSection(Skirmish Fight, PlayerCharacter SpellUser, string SpellName, LifeSimSpellCastContext SpellCastContext, BarrierSectionTarget Target, int Natural)
        {
            SpellBarrier TargetedBarrier = Target.Barrier;
            string ReachError = GetReachError(Fight, SpellUser, Target, SpellCastContext.RangeFeet);
            if (Target.Section.IsDestroyed || ReachError.Length > 0)
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText("'s ").AddAction(SpellName).AddText(" is lost: the section is out of its reach."));
                return;
            }

            // A spell that weakens the section lowers its Hardness; the same spell again doesn't lower it further.
            if (SpellCastContext.SectionHardnessReduction > 0)
            {
                Target.Section.HardnessReduction = Math.Max(Target.Section.HardnessReduction, SpellCastContext.SectionHardnessReduction);
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" casts ").AddAction(SpellName).AddText(" at a section of ")
                    .AddAction(TargetedBarrier.SourceSpell.CastSpell.Name).AddText("."));
                Fight.ReportOutcome(new CombatLogLine().AddText("The section's Hardness is now ").AddNumber(TargetedBarrier.GetHardness(Target.Section)).AddText("."));
                return;
            }

            StrikeRoll Roll = new StrikeRoll();
            Roll.Who = SpellUser;
            Roll.IsMagical = true;
            Roll.Packets.AddRange(SpellCastContext.ListDamage);
            CombatLogLine CastLine = new CombatLogLine().AddCombatant(SpellUser).AddText(" casts ").AddAction(SpellName).AddText(" at a section of ")
                .AddAction(TargetedBarrier.SourceSpell.CastSpell.Name);
            // Healing mends a living section, up to its Hit Points.
            if (SpellCastContext.ListHealing.Count > 0 && TargetedBarrier.Form.IsLiving)
            {
                int Healing = 0;
                foreach (DamageExpression SectionHealing in SpellCastContext.ListHealing)
                {
                    Healing += SectionHealing.Bonus;
                    for (int D = 0; D < SectionHealing.Count; D++)
                    {
                        Healing += RandomHelper.Next(SectionHealing.Faces) + 1;
                    }
                }

                int Mended = Math.Min(Healing, Target.Section.MaxHitPoints - Target.Section.HitPoints);
                Target.Section.HitPoints += Mended;
                Fight.Report(CastLine.AddText("."));
                Fight.ReportOutcome(new CombatLogLine().AddText("The section regains ").AddNumber(Mended).AddText(" HP, ").AddNumber(Target.Section.HitPoints).AddText(" HP now."));
                return;
            }

            Dictionary<string, int> DicDamageByType;
            if (SpellCastContext.Defense == Spell.Defenses.AC)
            {
                int MultipleAttackPenalty = 0;
                if (SpellUser.Combat.StrikesThisTurn > 0)
                {
                    MultipleAttackPenalty = PracticeMath.MapPenalty(SpellUser.Combat.StrikesThisTurn);
                }

                StrikeDegree Degree = PracticeMath.Degree(Natural, SpellCastContext.AttackBonus, MultipleAttackPenalty, TargetedBarrier.ArmorClass);
                if (Degree == StrikeDegree.CriticalSuccess && TargetedBarrier.Form.ImmuneToCriticalHits)
                {
                    Degree = StrikeDegree.Success;
                }

                SpellUser.Combat.StrikesThisTurn++;
                CastLine.AddText(": ").AddDegree(Degree).AddText(" (").AddNumber(Natural + SpellCastContext.AttackBonus - MultipleAttackPenalty).AddText(" vs AC ")
                    .AddNumber(TargetedBarrier.ArmorClass).AddText(").");
                DicDamageByType = FightRoll.GetSpellAttackDamageByType(Roll, Degree, 0);
                if (SpellCastContext.DestroysBarrierSection && Degree >= StrikeDegree.Success)
                {
                    DicDamageByType[string.Empty] = Target.Section.HitPoints + TargetedBarrier.GetHardness(Target.Section);
                }
            }
            else if (SpellCastContext.Defense == Spell.Defenses.None)
            {
                CastLine.AddText(".");
                DicDamageByType = FightRoll.RollDamageByType(SpellCastContext.ListDamage, SpellUser.ActiveSpells.GetBonus("Status", "Damage"));
            }
            else
            {
                CastLine.AddText(": a barrier doesn't save.");
                DicDamageByType = FightRoll.GetSavedDamageByType(Roll, FightRoll.RollSaveDamage(Roll, "Hit", 0), new SavingThrowResult(StrikeDegree.Failure, 1));
            }

            Fight.Report(CastLine);
            int Damage = TargetedBarrier.DamageSection(Target.Section, DicDamageByType, SpellCastContext.Outcome.IgnoredHardness, 0);
            TargetedBarrier.ReportSectionDamage(Fight, Target.Section, Damage);
        }
    }
}
