using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Disarm of a creature its user just struck, with the attack that struck it: the blow itself knocks at the first weapon it holds, and needs no free hand.
    public sealed class StruckDisarmManeuver : EncounterManeuver
    {
        // The Strike that hit the creature: the one its user made as part of the action, or else the one the action follows.
        private readonly StrikeContext FollowedStrike;
        // The Strike disarms by itself, as well as it hit, without a check.
        private readonly bool FollowsStrikeDegree;

        public StruckDisarmManeuver(StrikeContext FollowedStrike, bool FollowsStrikeDegree)
            : base(true, false, false, false, ManeuverMotion.Disarm)
        {
            this.FollowedStrike = FollowedStrike;
            this.FollowsStrikeDegree = FollowsStrikeDegree;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained();
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return AthleticsManeuverRules.IsWithinDisarmSizeLimit(Character, Target) && DisarmManeuver.GetLooseWeapon(Target) != null;
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Weapon StrikeWeapon = null;
            StrikeContext MadeStrike = Character.Combat.GetStrikeFollowed(FollowedStrike);
            if (MadeStrike != null)
            {
                StrikeWeapon = MadeStrike.Attack;
            }

            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (FollowsStrikeDegree)
            {
                StrikeDegree Degree = StrikeDegree.Success;
                if (MadeStrike.Roll.Critical)
                {
                    Degree = StrikeDegree.CriticalSuccess;
                }

                DisarmManeuver.ApplyDegree(Encounter, Character, Target, DisarmManeuver.GetLooseWeapon(Target), Degree);
                return;
            }

            DisarmManeuver.Disarm(Encounter, Character, Target, DisarmManeuver.GetLooseWeapon(Target), StrikeWeapon, Natural);
        }
    }
}
