using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Falls onto a foe under its user, who rolls off to the free space nearest to it (EncounterDropOntoFoe).
    public sealed class DropOntoFoeManeuver : EncounterManeuver
    {
        // A shorter fall hurts no one.
        private const float LowestFallFeet = 5f;
        private const float FarthestLandingFeet = 10f;

        private readonly int HorizontalFeet;
        private readonly int HeightFeetPerLevel;

        public DropOntoFoeManeuver(int HorizontalFeet, int HeightFeetPerLevel)
            : base(true)
        {
            this.HorizontalFeet = HorizontalFeet;
            this.HeightFeetPerLevel = HeightFeetPerLevel;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return Character.Movement.PhysicsDriven && !Character.Combat.Immobilized;
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            Vector3 Start = Character.Position;
            Vector3 TargetPlace = CombatFrame.PositionSeenBy(Character, Target);
            float HeightFeet = (Start.Z - TargetPlace.Z) / PracticeMath.ToUnits(1f);
            float GapUnits = Vector2.Distance(new Vector2(Start.X, Start.Y), new Vector2(TargetPlace.X, TargetPlace.Y)) - Character.CreatureSize.GetSpaceRadiusUnits()
                - Target.CreatureSize.GetSpaceRadiusUnits();
            if (HeightFeet <= LowestFallFeet || HeightFeet > HeightFeetPerLevel * Character.Level || GapUnits > PracticeMath.ToUnits(HorizontalFeet))
            {
                return false;
            }

            Vector3 Landing;
            return LandingSpace.GetNearestArrival(Fight, Character, TargetPlace, out Landing) && Vector3.Distance(Landing, TargetPlace) <= PracticeMath.ToUnits(FarthestLandingFeet)
                && LandingSpace.CanFallTo(Character, Landing);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Vector3 Landing;
            LandingSpace.GetNearestArrival(Fight, Character, CombatFrame.PositionSeenBy(Character, Target), out Landing);
            Vector3 DropPlace = new Vector3(Landing.X, Landing.Y, Character.Position.Z);
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" falls onto ").AddCombatant(Target).AddText("."));
            Fight.StartSequence(new EncounterDropOntoFoe(Fight, Character, Target, DropPlace), Character);
        }
    }
}
