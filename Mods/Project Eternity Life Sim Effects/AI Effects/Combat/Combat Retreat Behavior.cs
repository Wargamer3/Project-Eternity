using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Under the Retreat posture, strides away from the nearest hostile while it could reach the owner with a stride and a strike.
    /// </summary>
    public sealed class CombatRetreatBehavior : CombatTurnBehavior
    {
        public CombatRetreatBehavior()
            : base("Combat Retreat", 90)
        {
        }

        public override AIBehavior Copy()
        {
            CombatRetreatBehavior Clone = new CombatRetreatBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter())
            {
                return ListSteps;
            }

            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (Owner.Combat.Tactics.Posture != CombatTactics.Postures.Retreat || !Encounter.CanUseStride(Owner))
            {
                return ListSteps;
            }

            PlayerCharacter NearestHostile = Encounter.Fight.NearestHostile(Owner);
            if (NearestHostile == null)
            {
                return ListSteps;
            }

            float HostileNear;
            float HostileFar;
            FightStand.WeaponBand(NearestHostile, out HostileNear, out HostileFar);
            float ThreatDistance = PracticeMath.StrideUnits(NearestHostile) + HostileFar * PracticeMath.UnitsPerMeter;
            float Distance = CombatFrame.Distance(Owner, NearestHostile);
            if (Distance > ThreatDistance)
            {
                return ListSteps;
            }

            ListSteps.Add(new CombatStrideStep(Owner, Encounter, GetAIRetreatPlace(NearestHostile, Distance)));
            return ListSteps;
        }

        // Straight away from the hostile. In an action fight, the walls and the furniture turn it to where there is room.
        private Vector3 GetAIRetreatPlace(PlayerCharacter Hostile, float Distance)
        {
            PlayerCharacter Owner = Params.Owner;
            float RetreatUnits = PracticeMath.StrideUnits(Owner);
            if (Owner.Combat.CombatEncounter.RealTime)
            {
                Vector3 OpenPlace;
                if (SafePlaceAI.FindPlaceAway(Owner, Hostile, RetreatUnits, out OpenPlace) || SafePlaceAI.FindPlaceAway(Owner, Hostile, RetreatUnits / 2f, out OpenPlace))
                {
                    return OpenPlace;
                }
            }

            return FightStand.Point(Owner, CombatFrame.PositionSeenBy(Owner, Hostile), Distance + RetreatUnits);
        }
    }
}
