using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What it is worth to the AI to prepare to Aid an ally, as the last action of a turn: the damage a better attack roll adds to the next Strike of that ally.
    public static class CombatAidAI
    {
        // The action any creature can take, in Content/Life Sim/Capabilities.
        public const string AidPath = "Encounter Actions/Aid";
        private const int AidFeet = 30;
        private const int AidDifficultyClass = 15;
        // Each point of an attack roll turns about 1 roll in 20 into a hit, and 1 in 20 into a critical one.
        private const int PointWorthPercent = 10;
        private const int SuccessPoints = 1;
        private const int CriticalPoints = 2;
        // The modifier of an animal, which doesn't help anyone this way.
        private const int AnimalIntelligence = -4;

        // The ally it helps the most, or null when no one gains from it. A creature with a reaction of its own keeps it.
        public static PlayerCharacter GetAIBestAlly(Skirmish Fight, PlayerCharacter Helper, out int BestWorth)
        {
            BestWorth = 0;
            PlayerCharacter BestAlly = null;
            bool KeepsReaction = Helper.GetReactionSpells().Count > 0 || Helper.HasReactionForMoment(LifeSimRequirement.OpponentMovementRequirementName);
            if (KeepsReaction || Helper.GetAttributeModifier(PlayerCharacter.CharacterStats.INT) <= AnimalIntelligence)
            {
                return BestAlly;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == Helper || Combatant.CurrentHP <= 0 || !Fight.Relations.IsAllied(Helper, Combatant) || !OverworldEncounter.IsWithinRange(Helper, Combatant, AidFeet))
                {
                    continue;
                }

                int AidWorth = GetAIAidWorth(Fight, Helper, Combatant);
                if (AidWorth > BestWorth)
                {
                    BestWorth = AidWorth;
                    BestAlly = Combatant;
                }
            }

            return BestAlly;
        }

        private static int GetAIAidWorth(Skirmish Fight, PlayerCharacter Helper, PlayerCharacter HelpedAlly)
        {
            Weapon AllyWeapon = OverworldEncounter.GetEncounterStrikeWeapon(HelpedAlly);
            int BestDamage = 0;
            foreach (PlayerCharacter Foe in Fight.Bodies)
            {
                if (Foe.CurrentHP > 0 && Fight.Relations.IsHostile(HelpedAlly, Foe) && StrikeValueAI.CountAITurnStrikes(HelpedAlly, Foe, AllyWeapon, 1) > 0)
                {
                    BestDamage = Math.Max(BestDamage, StrikeValueAI.GetAIHitDamage(HelpedAlly, Foe, AllyWeapon, StrikeChoiceAI.GetAIStrikeType(HelpedAlly, AllyWeapon, Foe)));
                }
            }

            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.AddRoll(PracticeMath.AttackBonus(Helper, OverworldEncounter.GetEncounterStrikeWeapon(Helper)), 0, AidDifficultyClass);
            int Points = Odds.GetNaturals(StrikeDegree.Success) * SuccessPoints + Odds.GetNaturals(StrikeDegree.CriticalSuccess) * CriticalPoints;
            return BestDamage * Points * PointWorthPercent / (AIDegreeOdds.NaturalCount * 100);
        }
    }
}
