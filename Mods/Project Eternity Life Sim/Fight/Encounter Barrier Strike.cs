namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Strike at a section of a spell's barrier, whose cost is paid.
    public sealed class EncounterBarrierStrike : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly BarrierSectionTarget Target;
        private readonly Weapon Attack;
        private readonly int Natural;

        public EncounterBarrierStrike(Skirmish Fight, PlayerCharacter Attacker, BarrierSectionTarget Target, Weapon Attack, int Natural)
        {
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.Target = Target;
            this.Attack = Attack;
            this.Natural = Natural;
        }

        public override void PlayStages()
        {
            BarrierStrike.StrikeSection(Fight, Attacker, Target, Attack, Natural);
            IsComplete = true;
        }
    }
}
