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

            ListSteps.Add(new CombatStrideStep(Owner, Encounter, FightStand.Point(Owner, CombatFrame.PositionSeenBy(Owner, NearestHostile), Distance + PracticeMath.StrideUnits(Owner))));
            return ListSteps;
        }
    }
}
