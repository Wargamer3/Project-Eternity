using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Disarm of a creature its user just struck, with the attack that struck it: the blow itself knocks at the first weapon it holds, and needs no free hand.
    public sealed class StruckDisarmManeuver : EncounterManeuver
    {
        // The Strike that hit the creature: the one its user made as part of the action, or else the one the action follows.
        private readonly StrikeContext FollowedStrike;

        public StruckDisarmManeuver(StrikeContext FollowedStrike)
            : base(true, false, false, false, ManeuverMotion.Disarm)
        {
            this.FollowedStrike = FollowedStrike;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained();
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return AthleticsManeuverRules.IsWithinSizeLimit(Character, Target) && GetHeldWeapon(Target) != null;
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Weapon StrikeWeapon = null;
            StrikeContext MadeStrike = Character.Combat.GetStrikeFollowed(FollowedStrike);
            if (MadeStrike != null)
            {
                StrikeWeapon = MadeStrike.Attack;
            }

            DisarmManeuver.Disarm(Character.Combat.CombatEncounter, Character, Target, GetHeldWeapon(Target), StrikeWeapon, Natural);
        }

        // One that is worn, as a gauntlet, can't be knocked away.
        private static Weapon GetHeldWeapon(PlayerCharacter Holder)
        {
            foreach (Weapon HeldWeapon in Holder.Combat.GetHeldWeapons())
            {
                if (Holder.Combat.IsHoldingWeapon(HeldWeapon) && !WeaponGrip.IsWorn(HeldWeapon))
                {
                    return HeldWeapon;
                }
            }

            return null;
        }
    }
}
