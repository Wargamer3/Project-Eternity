namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A lasting spell acts on the other creature of a Strike once the Strike is over: the one a creature it affects damaged, as a wisp of fire that flies at it, or the one
    // that struck a creature it affects, as a body of ice that chills it.
    public sealed class EncounterSpellHitMoment : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly ActiveSpell HitSpell;
        private readonly PlayerCharacter ActedCreature;
        private readonly StrikeRoll Roll;
        private readonly string MomentRequirementName;

        public EncounterSpellHitMoment(Skirmish Fight, ActiveSpell HitSpell, PlayerCharacter ActedCreature, StrikeRoll Roll, string MomentRequirementName)
        {
            this.Fight = Fight;
            this.HitSpell = HitSpell;
            this.ActedCreature = ActedCreature;
            this.Roll = Roll;
            this.MomentRequirementName = MomentRequirementName;
        }

        public override void PlayStages()
        {
            IsComplete = true;
            if (ActedCreature.CurrentHP > 0 && HitSpell.SpellUser.ActiveSpells.IsLasting(HitSpell))
            {
                HitSpell.SourceCastableSpell.ApplyStrikeMoment(Fight, HitSpell, ActedCreature, MomentRequirementName, Roll);
            }
        }
    }
}
