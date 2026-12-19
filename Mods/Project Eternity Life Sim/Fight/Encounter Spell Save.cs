namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>A spell one creature saves against: its damage and conditions are applied once the save has its result.</summary>
    public sealed class EncounterSpellSave : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter SpellUser;
        private readonly PlayerCharacter Target;
        // What the log says first: the spell user casting the spell, or the spell reaching the creature again.
        private readonly CombatLogLine OpeningLine;
        private readonly StrikeRoll Roll;
        private readonly DefensiveSave SpellSave;

        public EncounterSpellSave(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target, CombatLogLine OpeningLine, StrikeRoll Roll, DefensiveSave SpellSave)
        {
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.Target = Target;
            this.OpeningLine = OpeningLine;
            this.Roll = Roll;
            this.SpellSave = SpellSave;
        }

        public override void PlayStages()
        {
            if (!SpellSave.HasResult())
            {
                return;
            }

            IsComplete = true;
            Fight.Report(OpeningLine);
            Fight.LastDamage = Fight.Spells.ApplySpellSave(SpellUser, Target, Roll, SpellSave.GetResult(), Fight.Spells.RollSpellSaveDamage(Roll));
        }
    }
}
