using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Damage that splashes from the target of an attack onto the creatures around it, friend or foe, as from a spell attack or a scattergun. Each takes it against its
    // own defenses.
    public static class DamageSplash
    {
        // The target of a Strike took the splash with the hit: the other creatures within the radius take it now.
        public static void AddStrikeSplash(Skirmish Fight, StrikeContext Context, PlayerCharacter StruckCreature, List<EncounterSequence> ListFollowUpSequence)
        {
            StrikeRoll Roll = Context.Roll;
            if (Roll.SplashDamage <= 0)
            {
                return;
            }

            foreach (PlayerCharacter SplashedCreature in GetSplashedCreatures(Fight, StruckCreature, Roll.SplashRadiusFeet))
            {
                if (SplashedCreature != StruckCreature && (SplashedCreature != Context.Attacker || !Roll.SplashSparesAttacker))
                {
                    StrikeRoll SplashRoll = new StrikeRoll();
                    SplashRoll.ListIgnoredResistanceType.AddRange(Roll.ListIgnoredResistanceType);
                    SplashRoll.IsMagical = Roll.IsMagical;
                    SplashRoll.DealsSplashDamage = true;
                    ListFollowUpSequence.Add(CreateDamage(Fight, Context.Attacker, SplashedCreature, Context.Attack.Name, Roll.DamageType, Roll.SplashDamage, SplashRoll));
                }
            }
        }

        // The target itself and the creatures within the range of it that can still be hurt.
        public static List<PlayerCharacter> GetSplashedCreatures(Skirmish Fight, PlayerCharacter Target, float RangeFeet)
        {
            List<PlayerCharacter> ListSplashedCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsInReach = Combatant == Target || CombatFrame.Distance(Target, Combatant) <= OverworldEncounter.GetReachUnits(Target, Combatant, RangeFeet);
                if (IsInReach && Combatant.CurrentHP > 0 && !Combatant.Combat.Dead)
                {
                    ListSplashedCreature.Add(Combatant);
                }
            }

            return ListSplashedCreature;
        }

        // SourceName is the spell or the weapon that splashes.
        public static EncounterAutomaticDamage CreateDamage(Skirmish Fight, PlayerCharacter Source, PlayerCharacter SplashedCreature, string SourceName, string DamageType, int Damage,
            StrikeRoll DamageRoll)
        {
            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DicDamageByType.Add(DamageType, Damage);
            CombatLogLine OpeningLine = new CombatLogLine().AddAction(SourceName).AddText(" splashes ").AddCombatant(SplashedCreature).AddText(".");
            return new EncounterAutomaticDamage(Fight, Source, SplashedCreature, SourceName, OpeningLine, DicDamageByType, false, DamageRoll);
        }
    }
}
