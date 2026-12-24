namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Seek whose cost is paid.
    public sealed class EncounterSeekAction : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Seeker;
        private readonly string ActionName;
        private readonly SpellDamageArea ScannedArea;
        private readonly int Natural;

        public EncounterSeekAction(Skirmish Fight, PlayerCharacter Seeker, string ActionName, SpellDamageArea ScannedArea, int Natural)
        {
            this.Fight = Fight;
            this.Seeker = Seeker;
            this.ActionName = ActionName;
            this.ScannedArea = ScannedArea;
            this.Natural = Natural;
        }

        public override void PlayStages()
        {
            EncounterSeek.ScanArea(Fight, Seeker, ActionName, ScannedArea, Natural);
            IsComplete = true;
        }
    }
}
