using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A grab without a check of a creature its user just struck: with a free hand, or with the weapon that struck it when that one has the trait to grapple.
    public sealed class StruckGrabManeuver : EncounterManeuver
    {
        // The Strike that hit the creature: the one its user made as part of the action, or else the one the action follows.
        private readonly StrikeContext FollowedStrike;
        private readonly string GrappleTraitPath;

        public StruckGrabManeuver(StrikeContext FollowedStrike, string GrappleTraitPath)
            : base(true, false, false, false, ManeuverMotion.Grapple)
        {
            this.FollowedStrike = FollowedStrike;
            this.GrappleTraitPath = GrappleTraitPath;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained();
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            if (!AthleticsManeuverRules.IsWithinSizeLimit(Character, Target))
            {
                return false;
            }

            return GetGrapplingWeapon(Character, Target) != null
                || (AthleticsManeuverRules.HasManeuverHand(Fight, Character) && CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetMeleeReachUnits(Character, Target, null));
        }

        public override int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            if (Target.Combat.StaysHeldAfterTurnOf(Character))
            {
                return 0;
            }

            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.Add(StrikeDegree.Success, AIDegreeOdds.NaturalCount);
            return ManeuverWeakeningAI.GetAIWeakening(Fight, Character, Target, Odds, new ManeuverHarm("Grabbed", 0), new ManeuverHarm("Grabbed", 0));
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Weapon GripWeapon = GetGrapplingWeapon(Character, Target);
            if (GripWeapon == null)
            {
                AthleticsManeuverRules.FreeManeuverHand(Character);
            }

            Target.Combat.HoldWithGrapple(Character, false, OverworldEncounter.GetMeleeReachUnits(Character, Target, GripWeapon), GripWeapon == null);
            OverworldEncounter.FaceStrikeTarget(Target, Character);
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" grabs ").AddCombatant(Target).AddText("."));
            AthleticsManeuverRules.OfferGrapple(Fight, Character, Target, GripWeapon, StrikeDegree.Success);
        }

        private Weapon GetGrapplingWeapon(PlayerCharacter Character, PlayerCharacter Target)
        {
            StrikeContext MadeStrike = Character.Combat.GetStrikeFollowed(FollowedStrike);
            if (MadeStrike == null || MadeStrike.Attack == null || !MadeStrike.Attack.HasTraitAsset(GrappleTraitPath)
                || CombatFrame.Distance(Character, Target) > OverworldEncounter.GetMeleeReachUnits(Character, Target, MadeStrike.Attack))
            {
                return null;
            }

            return MadeStrike.Attack;
        }
    }
}
