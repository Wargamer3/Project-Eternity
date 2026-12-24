using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage a Strike also deals beside the creature it hit: the attacker chooses the creatures one by one, and each takes what the weapon dice showed against its own defenses.
    public sealed class EncounterAdjacentDamage : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter StruckCreature;
        private readonly StrikeRoll Roll;
        private readonly int CreatureCount;
        private readonly List<PlayerCharacter> ListHurtCreature;
        private SpellTargetChoice CreatureChoice;
        private EncounterAutomaticDamage AdjacentDamage;

        public EncounterAdjacentDamage(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter StruckCreature, StrikeRoll Roll, int CreatureCount)
        {
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.StruckCreature = StruckCreature;
            this.Roll = Roll;
            this.CreatureCount = CreatureCount;
            ListHurtCreature = new List<PlayerCharacter>();
        }

        public override void PlayStages()
        {
            while (!IsComplete)
            {
                if (CreatureChoice == null)
                {
                    List<PlayerCharacter> ListTarget = GetTargets();
                    if (ListHurtCreature.Count >= CreatureCount || ListTarget.Count == 0)
                    {
                        IsComplete = true;
                        return;
                    }

                    CreatureChoice = Fight.AskTarget(new SpellTargetChoice(Attacker, "The critical hit also hurts a creature beside " + StruckCreature.Name + ":", ListTarget));
                }

                if (!CreatureChoice.Answered)
                {
                    return;
                }

                if (CreatureChoice.ChosenTarget == null)
                {
                    IsComplete = true;
                    return;
                }

                if (AdjacentDamage == null)
                {
                    AdjacentDamage = CreateDamage(CreatureChoice.ChosenTarget);
                }

                AdjacentDamage.PlayStages();
                if (!AdjacentDamage.IsComplete)
                {
                    return;
                }

                ListHurtCreature.Add(CreatureChoice.ChosenTarget);
                CreatureChoice = null;
                AdjacentDamage = null;
            }
        }

        // The enemies beside the struck creature and within the reach of the weapon that the attack roll would have hit.
        private List<PlayerCharacter> GetTargets()
        {
            float ReachFeet = MeleeReach.GetFeet(Attacker, Roll.Weapon);
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == StruckCreature || Combatant.CurrentHP <= 0 || ListHurtCreature.Contains(Combatant) || !Fight.Relations.IsHostile(Attacker, Combatant))
                {
                    continue;
                }

                if (OverworldEncounter.IsWithinRange(StruckCreature, Combatant, 5f) && OverworldEncounter.IsWithinRange(Attacker, Combatant, ReachFeet)
                    && Fight.HasLineOfEffect(Attacker, Combatant) && Fight.ArmorOf(Combatant, 0, Fight.GetDefenseBonus(Combatant, false, false)) < Roll.AttackTotal)
                {
                    ListTarget.Add(Combatant);
                }
            }

            return ListTarget;
        }

        private EncounterAutomaticDamage CreateDamage(PlayerCharacter HurtCreature)
        {
            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DicDamageByType.Add(Roll.DamageType, Roll.WeaponDiceDamage);
            StrikeRoll AdjacentRoll = new StrikeRoll();
            AdjacentRoll.ListIgnoredResistanceType.AddRange(Roll.ListIgnoredResistanceType);
            AdjacentRoll.IsMagical = Roll.IsMagical;
            CombatLogLine OpeningLine = new CombatLogLine().AddAction(Roll.Weapon.Name).AddText(" also hurts ").AddCombatant(HurtCreature).AddText(".");
            return new EncounterAutomaticDamage(Fight, Attacker, HurtCreature, Roll.Weapon.Name, OpeningLine, DicDamageByType, Roll.NonlethalStrike, AdjacentRoll);
        }
    }
}
