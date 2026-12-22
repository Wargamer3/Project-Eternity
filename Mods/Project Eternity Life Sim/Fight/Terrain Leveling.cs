using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell that evens out the ground attempts to counteract the difficult terrain other spells left where its zone lies: the zones it counteracts are normal ground
    // there while it lasts (SpellZoneLeveling).
    public static class TerrainLeveling
    {
        public static void CounteractTerrain(Skirmish Fight, ActiveSpell LevelingSpell, int CounteractRank, int CheckModifier, int Natural)
        {
            List<ActiveSpell> ListCheckedSpell = new List<ActiveSpell>();
            foreach (SpellZone LeveledZone in LevelingSpell.ListZone)
            {
                if (LeveledZone.Leveling == null)
                {
                    continue;
                }

                foreach (SpellZone TerrainZone in Fight.GetSpellZones())
                {
                    ActiveSpell TerrainSpell = TerrainZone.SourceSpell;
                    if (TerrainSpell == LevelingSpell || ListCheckedSpell.Contains(TerrainSpell) || !TerrainZone.SlowsMovement() || !LeveledZone.Leveling.CanCounteract(TerrainSpell)
                        || !AreOverlapping(LeveledZone, TerrainZone))
                    {
                        continue;
                    }

                    ListCheckedSpell.Add(TerrainSpell);
                    StrikeDegree Degree = PracticeMath.Degree(Natural, CheckModifier, 0, TerrainSpell.DifficultyClass);
                    CombatLogLine CheckLine = new CombatLogLine().AddCombatant(LevelingSpell.SpellUser);
                    if (CounteractRules.Counteracts(Degree, CounteractRank, TerrainSpell.CastRank))
                    {
                        LeveledZone.Leveling.CounteractSpell(TerrainSpell);
                        CheckLine.AddText(" evens out the ground of ");
                    }
                    else
                    {
                        CheckLine.AddText(" fails to even out the ground of ");
                    }

                    Fight.ReportOutcome(CheckLine.AddAction(TerrainSpell.CastSpell.Name).AddText(": ").AddDegree(Degree).AddText("."));
                }
            }
        }

        // True when the other zone covers the middle of one of the 5-foot squares of the leveled one.
        private static bool AreOverlapping(SpellZone LeveledZone, SpellZone TerrainZone)
        {
            SpellDamageArea LeveledArea = LeveledZone.GetPlacedArea();
            SpellZoneSquares LeveledSquares = new SpellZoneSquares(new SpellZoneSquareRules(false, false, false, 0, string.Empty), LeveledArea);
            foreach (Point Square in LeveledSquares.GetSquares(LeveledArea))
            {
                if (TerrainZone.ContainsPoint(LeveledSquares.GetCenter(Square), LeveledArea.Frame))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
