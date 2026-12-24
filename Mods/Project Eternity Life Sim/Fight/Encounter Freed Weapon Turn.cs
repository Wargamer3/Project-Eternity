using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a released weapon does as the turn of its wielder ends: it flies to its enemy, then Strikes it when it is within reach or flies again, and a flat check says
    /// whether it stays in the air.
    /// </summary>
    public sealed class EncounterFreedWeaponTurn : EncounterSequence
    {
        public enum Stages { FirstFlight, FlyOrStrike, KeepFlying }

        private readonly OverworldEncounter Encounter;
        private readonly FreedWeapon ActiveWeapon;
        // The end of its last flight.
        private StrikeContact FlightEnd;
        // Null while it made no Strike.
        private EncounterStrike MadeStrike;
        private Stages Stage;

        public EncounterFreedWeaponTurn(OverworldEncounter Encounter, FreedWeapon ActiveWeapon)
        {
            this.Encounter = Encounter;
            this.ActiveWeapon = ActiveWeapon;
            FlightEnd = new StrikeContact(0d);
            Stage = Stages.FirstFlight;
        }

        public override void PlayStages()
        {
            // It lost its wielder while it flew.
            if (ActiveWeapon.IsFalling && MadeStrike == null)
            {
                IsComplete = true;
                return;
            }

            if (Stage == Stages.FirstFlight)
            {
                Fly();
                Stage = Stages.FlyOrStrike;
            }

            if (!FlightEnd.IsReached())
            {
                return;
            }

            if (Stage == Stages.FlyOrStrike)
            {
                if (!Strike())
                {
                    Fly();
                }

                Stage = Stages.KeepFlying;
            }

            if (!FlightEnd.IsReached() || (MadeStrike != null && !MadeStrike.IsComplete))
            {
                return;
            }

            // What its Strike caused can have taken it out of the air already, as the death of its wielder.
            if (!ActiveWeapon.IsFalling)
            {
                CheckFall();
            }

            IsComplete = true;
        }

        // The creature its wielder attacked last, or once that one is down the enemy nearest to the weapon, among those its wielder can detect. Null when there is none.
        private PlayerCharacter GetTarget()
        {
            PlayerCharacter NearestEnemy = null;
            float NearestDistance = float.MaxValue;
            foreach (PlayerCharacter Body in Encounter.Fight.Bodies)
            {
                if (!IsEnemyInSight(Body))
                {
                    continue;
                }

                if (Body == ActiveWeapon.Wielder.Combat.RoundStrikes.LastAttackedCreature)
                {
                    return Body;
                }

                float Distance = Vector3.Distance(ActiveWeapon.Position, CombatFrame.PositionIn(Body, ActiveWeapon.Frame));
                if (Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    NearestEnemy = Body;
                }
            }

            return NearestEnemy;
        }

        // A dying wielder still counts: IsEnemy doesn't read its Hit Points.
        private bool IsEnemyInSight(PlayerCharacter Body)
        {
            return Body.CurrentHP > 0 && Encounter.Fight.Relations.IsEnemy(ActiveWeapon.Wielder, Body) && EncounterAwareness.CanTarget(Encounter.Fight, ActiveWeapon.Wielder, Body);
        }

        // Nothing happens when its enemy is already within reach or when it has none.
        private void Fly()
        {
            PlayerCharacter Target = GetTarget();
            if (Target == null)
            {
                return;
            }

            PlayerCharacter Striker = ActiveWeapon.CreateStriker();
            FreedWeaponRoute Route = new FreedWeaponRoute(Encounter, ActiveWeapon, Striker, Target);
            if (Route.IsWithinReach())
            {
                return;
            }

            List<Vector3> ListFlownPoint = Route.GetFlight(ActiveWeapon.Rules.FlySpeedFeet);
            if (ListFlownPoint.Count < 2)
            {
                return;
            }

            int FlownFeet = Convert.ToInt32(PracticeMath.LengthOf(ListFlownPoint) / PracticeMath.ToUnits(1f));
            FlightEnd = Encounter.AddStrikeContact(ActiveWeapon.FlyThrough(ListFlownPoint));
            Encounter.Fight.Report(new CombatLogLine().AddCombatant(Striker).AddText(" flies ").AddNumber(FlownFeet).AddText(" feet toward ").AddCombatant(Target).AddText("."));
        }

        // False when its enemy isn't within reach.
        private bool Strike()
        {
            PlayerCharacter Target = GetTarget();
            if (Target == null)
            {
                return false;
            }

            PlayerCharacter Striker = ActiveWeapon.CreateStriker();
            FreedWeaponRoute Route = new FreedWeaponRoute(Encounter, ActiveWeapon, Striker, Target);
            if (!Route.IsWithinReach() || !Encounter.IsStrikeTarget(Striker, Target, ActiveWeapon.Weapon))
            {
                return false;
            }

            MadeStrike = Encounter.Fight.Strikes.StartSubordinateStrike(Striker, Target, ActiveWeapon.Weapon, RandomHelper.Next(20) + 1, string.Empty, null, false);
            return MadeStrike != null;
        }

        private void CheckFall()
        {
            int Natural = FightRoll.RollFlatCheck(Encounter.Fight);
            int Difficulty = ActiveWeapon.Rules.FallDifficulty;
            ActiveWeapon.IsFalling = Natural < Difficulty;
            CombatLogLine CheckLine = new CombatLogLine().AddCombatant(ActiveWeapon.Wielder).AddText("'s ").AddAction(ActiveWeapon.Weapon.Name);
            if (ActiveWeapon.IsFalling)
            {
                CheckLine.AddText(" falls to the ground: flat check ");
            }
            else
            {
                CheckLine.AddText(" stays in the air: flat check ");
            }

            Encounter.Fight.Report(CheckLine.AddNumber(Natural).AddText(" against DC ").AddNumber(Difficulty).AddText("."));
        }
    }
}
