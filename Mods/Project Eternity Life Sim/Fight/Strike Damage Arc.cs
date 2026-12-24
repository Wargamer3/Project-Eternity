using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of a critical hit that arcs from the struck creature to the enemies of the attacker nearest to it, as the electricity of a shock weapon. Each takes as
    // much as was rolled, against its own defenses.
    public static class StrikeDamageArc
    {
        public static void AddArcs(Skirmish Fight, StrikeContext Context, PlayerCharacter StruckCreature, List<EncounterSequence> ListFollowUpSequence)
        {
            for (int E = 0; E < Context.ListExtraDamage.Count; E++)
            {
                DamagePacket ExtraDamage = Context.ListExtraDamage[E];
                if (ExtraDamage.ArcCreatureCount <= 0)
                {
                    continue;
                }

                foreach (PlayerCharacter ArcedCreature in GetArcedCreatures(Fight, Context.Attacker, StruckCreature, ExtraDamage))
                {
                    Dictionary<string, int> DicDamageByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    DicDamageByType.Add(ExtraDamage.Type, Context.ListExtraAmount[E]);
                    StrikeRoll ArcRoll = new StrikeRoll();
                    ArcRoll.ListIgnoredResistanceType.AddRange(Context.Roll.ListIgnoredResistanceType);
                    ArcRoll.IsMagical = Context.Roll.IsMagical;
                    CombatLogLine OpeningLine = new CombatLogLine().AddText("The " + ExtraDamage.Type.ToLowerInvariant() + " arcs from ").AddCombatant(StruckCreature)
                        .AddText(" to ").AddCombatant(ArcedCreature).AddText(".");
                    ListFollowUpSequence.Add(new EncounterAutomaticDamage(Fight, Context.Attacker, ArcedCreature, Context.Attack.Name, OpeningLine, DicDamageByType, false, ArcRoll));
                }
            }
        }

        private static List<PlayerCharacter> GetArcedCreatures(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter StruckCreature, DamagePacket ArcingDamage)
        {
            List<PlayerCharacter> ListInReach = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != StruckCreature && Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(Attacker, Combatant)
                    && OverworldEncounter.IsWithinRange(StruckCreature, Combatant, ArcingDamage.ArcRadiusFeet) && Fight.HasLineOfEffect(StruckCreature, Combatant))
                {
                    ListInReach.Add(Combatant);
                }
            }

            List<PlayerCharacter> ListArcedCreature = new List<PlayerCharacter>();
            while (ListArcedCreature.Count < ArcingDamage.ArcCreatureCount && ListInReach.Count > 0)
            {
                PlayerCharacter NearestCreature = ListInReach[0];
                foreach (PlayerCharacter CreatureInReach in ListInReach)
                {
                    if (CombatFrame.Distance(StruckCreature, CreatureInReach) < CombatFrame.Distance(StruckCreature, NearestCreature))
                    {
                        NearestCreature = CreatureInReach;
                    }
                }

                ListArcedCreature.Add(NearestCreature);
                ListInReach.Remove(NearestCreature);
            }

            return ListArcedCreature;
        }
    }
}
