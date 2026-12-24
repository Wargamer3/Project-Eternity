namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Shove a spell makes for its user, with the spell attack modifier instead of Athletics, against a creature the spell reaches: no hand and no reach is needed.
    public sealed class SpellShoveManeuver : EncounterManeuver
    {
        private readonly string SpellName;
        private readonly int SpellAttackBonus;

        public SpellShoveManeuver(string SpellName, int SpellAttackBonus)
            : base(true, true, false, false, ManeuverMotion.Shove)
        {
            this.SpellName = SpellName;
            this.SpellAttackBonus = SpellAttackBonus;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained();
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return AthleticsManeuverRules.IsWithinSizeLimit(Character, Target);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, null);
            Character.Combat.CountAttack(Target);
            int DC = Target.Combat.GetForcedMovementDefenseDC(SaveDifficulty.GetManeuverDC(Target, "Fortitude", "Shove"));
            StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Character, Target, "Athletics", Natural, SpellAttackBonus, Penalty, DC);
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Shove").AddText(" on ").AddCombatant(Target).AddText(" with ").AddAction(SpellName)
                .AddText(": ").AddDegree(Degree).AddText("."));
            if (Degree == StrikeDegree.CriticalFailure)
            {
                Character.Combat.Prone = true;
            }
            else if (Degree != StrikeDegree.Failure)
            {
                DisplacementManeuver.PushAsShove(Fight, Character, Target, Degree == StrikeDegree.CriticalSuccess);
            }
        }
    }
}
