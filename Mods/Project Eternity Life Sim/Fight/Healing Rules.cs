using System;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Hit Points a spell's healing restores once the spells on the creature changed it: their bonuses first, then what they take from it, then the checks it depends on.
    public static class HealingRules
    {
        private const int CheckImmunityRounds = 10;

        public static int GetRestoredHitPoints(Skirmish Fight, PlayerCharacter Target, int HealAmount, HealingSource Source)
        {
            if (HealAmount <= 0)
            {
                return 0;
            }

            int RestoredHitPoints = HealAmount + Target.ActiveSpells.GetHealingReceivedBonus(Source);
            RestoredHitPoints -= Target.ActiveSpells.ReduceHealing(Source, RestoredHitPoints);
            foreach (ActiveSpell AffectingSpell in Target.ActiveSpells.GetAffectingSpells())
            {
                foreach (ActiveSpellHealingCheck HinderingCheck in AffectingSpell.ListHealingCheck)
                {
                    if (RestoredHitPoints > 0 && Source.HasOneTrait(HinderingCheck.TraitPaths))
                    {
                        RestoredHitPoints = GetCheckedHealing(Fight, Target, RestoredHitPoints, Source, AffectingSpell, HinderingCheck.Save);
                    }
                }
            }

            return Math.Max(0, RestoredHitPoints);
        }

        private static int GetCheckedHealing(Skirmish Fight, PlayerCharacter Target, int HealAmount, HealingSource Source, ActiveSpell CheckingSpell, string Save)
        {
            if (Save.Length == 0)
            {
                int CounteractModifier = Fight.Spells.GetCounteractModifier(CheckingSpell.SpellUser, CheckingSpell.SourceCastableSpell.GetSourceName());
                StrikeDegree CounteractDegree = PracticeMath.Degree(RandomHelper.Next(20) + 1, CounteractModifier, 0, Source.DifficultyClass);
                if (!CounteractRules.Counteracts(CounteractDegree, CheckingSpell.CastRank, Source.SourceSpell.CastRank))
                {
                    return HealAmount;
                }

                Fight.ReportOutcome(new CombatLogLine().AddAction(CheckingSpell.CastSpell.Name).AddText(" counteracts the healing of ").AddCombatant(Target).AddText(": ")
                    .AddDegree(CounteractDegree).AddText("."));
                return 0;
            }

            string ImmunityKey = SpellOutcomeRules.GetImmunityKey(CheckingSpell.CastSpell);
            if (Target.Combat.HasTemporaryImmunity(ImmunityKey))
            {
                return HealAmount;
            }

            StrikeDegree Degree = Target.Combat.GetSaveResult(Save, RandomHelper.Next(20) + 1, Target.Combat.GetSaveModifier(Save, 0), 0, CheckingSpell.DifficultyClass).Degree;
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" rolled ").AddAction(Save).AddText(" to be healed in ").AddAction(CheckingSpell.CastSpell.Name)
                .AddText(": ").AddDegree(Degree).AddText("."));
            switch (Degree)
            {
                case StrikeDegree.CriticalSuccess:
                    SpellOutcomeRules.GrantTemporaryImmunity(Target, ImmunityKey, CheckImmunityRounds, 0d);
                    return HealAmount;

                case StrikeDegree.Success:
                    return HealAmount;

                case StrikeDegree.Failure:
                    return HealAmount / 2;

                default:
                    return 0;
            }
        }
    }
}
