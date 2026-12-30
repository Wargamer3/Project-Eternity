using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A being a spell called for a moment. It isn't quite a creature: it takes no part in the fight but for its two sets of actions, nothing touches it, and it stands in
    // nobody's way.
    public sealed class IncarnateBeing
    {
        // How many times faster than a walk it moves, and runs over those in its way.
        private const float MovePace = 3f;
        private const float RunPace = 6f;
        // It goes faster yet when the way is long, so as not to be waited for.
        private const float LongestMoveSeconds = 5f;

        public readonly PlayerCharacter Body;
        public readonly IncarnateRules Rules;
        // It is moving or taking its last actions.
        public bool HasStartedDeparture;

        private IncarnateBeing(PlayerCharacter Body, IncarnateRules Rules)
        {
            this.Body = Body;
            this.Rules = Rules;
        }

        // The being appears at the point, in the frame of the spell user's chunk, or in the free space nearest to it when something stands there.
        public static void Call(OverworldEncounter Encounter, ActiveSpell CallingSpell, IncarnateRules Rules, Vector3 Point)
        {
            PlayerCharacter Body = Encounter.BringIncarnate(CallingSpell, Rules.CreateEntry(CallingSpell.SpellUser.Level), Point);
            Vector3 FreeSpace;
            // Past a border, it stands in the next chunk already: its own position is in the frame of that one.
            Body.Combat.SpaceSharing.SharesAnySpaceByNature = Rules.SharesSpaces;
            if (LandingSpace.GetNearestArrival(Encounter.Fight, Body, Body.Position, out FreeSpace))
            {
                Body.Movement.PlaceAt(FreeSpace);
            }

            if (Rules.BodyCount > 1)
            {
                Body.Animation.Troop = new BodyTroop(Rules.BodyCount, Rules.BodySize, CharacterSize.GetSpaceRadiusUnits(Rules.Size));
            }

            Body.Animation.RefreshBodySize();
            CallingSpell.Being = new IncarnateBeing(Body, Rules);
        }

        // The physics of the world only moves the characters of the players: the being gets a body in it once it moves, to fly or to run straight over the ground. It loses it as
        // it is gone.
        public void TakePhysicalBody()
        {
            if (Body.Movement.Physics != null)
            {
                Body.Movement.Physics.Adopt(Body);
            }
        }

        // The move it makes before it departs, at its best Speed.
        public GrantedMoveRules CreateMoveRules()
        {
            GrantedMoveRules MoveRules = new GrantedMoveRules();
            MoveRules.AllowedMoves = GrantedMoveRules.Moves.Stride;
            MoveRules.Distance = GrantedMoveRules.Distances.Feet;
            MoveRules.DistanceFeet = Rules.SpeedFeet;
            if (Rules.Flies)
            {
                MoveRules.AllowedMoves = GrantedMoveRules.Moves.Fly;
                MoveRules.GivesFlight = true;
            }

            MoveRules.Pace = GetPace(Rules.SpeedFeet, MovePace);
            MoveRules.PrefersStraightWay = true;
            MoveRules.ProvokesReactions = false;
            MoveRules.IgnoresHazards = true;
            MoveRules.IgnoresSpeedPenalties = true;
            MoveRules.Crossing = GrantedMoveRules.Crossings.EveryCreature;
            return MoveRules;
        }

        // The run along the line of an action, as far as the line goes.
        public GrantedMoveRules CreateRunRules(int DistanceFeet)
        {
            GrantedMoveRules RunRules = CreateMoveRules();
            RunRules.DistanceFeet = DistanceFeet;
            RunRules.Pace = GetPace(DistanceFeet, RunPace);
            return RunRules;
        }

        private float GetPace(int DistanceFeet, float LowestPace)
        {
            return MathF.Max(LowestPace, PracticeMath.ToUnits(DistanceFeet) / (LongestMoveSeconds * Body.Movement.BaseMoveSpeed));
        }
    }
}
