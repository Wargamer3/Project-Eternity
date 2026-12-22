using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of a spell's area reaches the sections of the barriers in it, as a fireball that melts a wall of ice. A barrier doesn't dodge: a section takes the
    // damage a creature that failed its save would. A section is in the area when the middle of its foot or its center is. The barriers the same cast raises, as the
    // stalagmite in the middle of a garden of stone, rise from the area and are spared by it.
    public static class BarrierAreaDamage
    {
        public static void DamageSectionsInArea(Skirmish Fight, string SpellName, SpellDamageArea Area, Dictionary<string, int> DicDamageByType, ActiveSpell RaisingSpell)
        {
            foreach (SpellBarrier StandingBarrier in Fight.GetSpellBarriers())
            {
                if (!StandingBarrier.Form.HasHitPoints || StandingBarrier.SourceSpell == RaisingSpell)
                {
                    continue;
                }

                SpellDamageArea BarrierArea = Area.InFrame(StandingBarrier.Frame);
                foreach (BarrierSection Section in StandingBarrier.ListSection)
                {
                    if (Section.IsDestroyed || (!BarrierArea.Contains(Section.GetCenter()) && !BarrierArea.Contains((Section.Start + Section.End) * .5f)))
                    {
                        continue;
                    }

                    int Damage = StandingBarrier.DamageSection(Section, DicDamageByType);
                    Fight.Report(new CombatLogLine().AddAction(SpellName).AddText(" reaches a section of ").AddAction(StandingBarrier.SourceSpell.CastSpell.Name).AddText("."));
                    StandingBarrier.ReportSectionDamage(Fight, Section, Damage);
                }
            }
        }
    }
}
