using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell discharges the damage it stored at a creature beside the one it affects, which chooses it, as a weapon that lets out the sound of the blows it struck.
    public sealed class EncounterSpellDischarge : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly ActiveSpell DischargedSpell;
        private readonly PlayerCharacter Holder;
        private readonly string DamageType;
        private readonly int Damage;
        private SpellTargetChoice TargetChoice;
        private EncounterAutomaticDamage DischargeDamage;

        public EncounterSpellDischarge(Skirmish Fight, ActiveSpell DischargedSpell, PlayerCharacter Holder, string DamageType, int Damage)
        {
            this.Fight = Fight;
            this.DischargedSpell = DischargedSpell;
            this.Holder = Holder;
            this.DamageType = DamageType;
            this.Damage = Damage;
        }

        public override void PlayStages()
        {
            if (TargetChoice == null)
            {
                List<PlayerCharacter> ListAdjacentCreature = GetAdjacentCreatures();
                if (ListAdjacentCreature.Count == 0)
                {
                    IsComplete = true;
                    return;
                }

                string Prompt = "Discharge " + DischargedSpell.CastSpell.Name + " (" + Damage + " " + DamageType.ToLowerInvariant() + ") at which creature?";
                TargetChoice = Fight.AskSpellTarget(Holder, Prompt, DischargedSpell.SourceCastableSpell, ListAdjacentCreature, true);
            }

            if (!TargetChoice.Answered)
            {
                return;
            }

            if (TargetChoice.ChosenTarget == null)
            {
                IsComplete = true;
                return;
            }

            if (DischargeDamage == null)
            {
                Dictionary<string, int> DicDamageByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                DicDamageByType.Add(DamageType, Damage);
                CombatLogLine OpeningLine = new CombatLogLine().AddAction(DischargedSpell.CastSpell.Name).AddText(" discharges from ").AddCombatant(Holder).AddText(" at ")
                    .AddCombatant(TargetChoice.ChosenTarget).AddText(".");
                DischargeDamage = new EncounterAutomaticDamage(Fight, DischargedSpell.SpellUser, TargetChoice.ChosenTarget, DischargedSpell.CastSpell.Name, OpeningLine, DicDamageByType, false,
                    Spellcast.CreateAutomaticDamageRoll());
            }

            DischargeDamage.PlayStages();
            IsComplete = DischargeDamage.IsComplete;
        }

        private List<PlayerCharacter> GetAdjacentCreatures()
        {
            List<PlayerCharacter> ListAdjacentCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != Holder && Combatant.CurrentHP > 0 && OverworldEncounter.IsWithinRange(Holder, Combatant, 5f) && Fight.HasLineOfEffect(Holder, Combatant))
                {
                    ListAdjacentCreature.Add(Combatant);
                }
            }

            return ListAdjacentCreature;
        }
    }
}
