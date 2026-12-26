namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weight of a blow drives the creature it struck back as a Shove that succeeds would. One that can flatten it rolls Athletics against its Fortitude: on a success
    // the creature is Shoved, then Tripped, and on a failure it is only pushed.
    public sealed class StruckPushManeuver : EncounterManeuver
    {
        // The Strike that hit the creature: the one its user made as part of the action, or else the one the action follows.
        private readonly StrikeContext FollowedStrike;
        private readonly bool FlattensTarget;
        // The push is as good as the Strike was, twice as far for a critical hit, and the Stride after it triggers no reactions.
        private readonly bool FollowsStrikeDegree;
        // How far the push goes, twice as far when it is critical. 0 for the distance of a Shove.
        private readonly int PushFeet;

        public StruckPushManeuver(StrikeContext FollowedStrike, bool FlattensTarget, bool FollowsStrikeDegree)
            : this(FollowedStrike, FlattensTarget, FollowsStrikeDegree, 0)
        {
        }

        public StruckPushManeuver(StrikeContext FollowedStrike, bool FlattensTarget, bool FollowsStrikeDegree, int PushFeet)
            : base(true, false, false, false, ManeuverMotion.Shove)
        {
            this.PushFeet = PushFeet;
            this.FollowedStrike = FollowedStrike;
            this.FlattensTarget = FlattensTarget;
            this.FollowsStrikeDegree = FollowsStrikeDegree;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained();
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            StrikeContext MadeStrike = Character.Combat.GetStrikeFollowed(FollowedStrike);
            return MadeStrike != null && CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetMeleeReachUnits(Character, Target, MadeStrike.Attack);
        }

        // The push needs no check.
        public override int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.Add(StrikeDegree.Success, AIDegreeOdds.NaturalCount);
            return PushWeakeningAI.GetAIWeakening(Fight, Character, Target, Odds, GetPushSteps());
        }

        private int GetPushSteps()
        {
            if (PushFeet > 0)
            {
                return PushFeet / 5;
            }

            return 1;
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            CombatLogLine PushLine = new CombatLogLine().AddCombatant(Character).AddText(" knocks ").AddCombatant(Target).AddText(" back");
            StrikeDegree Degree = StrikeDegree.Failure;
            if (FlattensTarget)
            {
                int Bonus = Character.Combat.GetSkillAttackModifier("Athletics") - Character.Combat.CircumstancePenalty("Athletics");
                int DC = Target.Combat.GetForcedMovementDefenseDC(SaveDifficulty.GetDC(Target, "Fortitude"));
                Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Character, Target, "Athletics", Natural, Bonus, 0, DC);
                PushLine.AddText(": ").AddDegree(Degree);
            }

            Fight.Report(PushLine.AddText("."));
            bool IsCriticalPush = Degree == StrikeDegree.CriticalSuccess || (FollowsStrikeDegree && Character.Combat.GetStrikeFollowed(FollowedStrike).Roll.Critical);
            DisplacementManeuver.PushAsShove(Fight, Character, Target, IsCriticalPush, !FollowsStrikeDegree, GetPushSteps());
            if (Degree >= StrikeDegree.Success && Target.CurrentHP > 0)
            {
                TripManeuver.KnockDown(Character, Target, Degree == StrikeDegree.CriticalSuccess);
            }
        }
    }
}
