namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature a spell reached uses an action of its own while the spell is still being cast, at a creature it chooses.
    public sealed class EncounterTargetAction : EncounterSequence
    {
        private readonly EncounterGrantedSpellAtOnce ActionCast;

        public EncounterTargetAction(Skirmish Fight, PlayerCharacter ActingCreature, string ActionPath)
        {
            ActionCast = new EncounterGrantedSpellAtOnce(Fight, new CastableSpell(ActingCreature, new Spell(ActionPath)));
        }

        public override void PlayStages()
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            ActionCast.PlayStages();
            SpellCasts.EndNestedCast();
            IsComplete = ActionCast.IsComplete;
        }
    }
}
