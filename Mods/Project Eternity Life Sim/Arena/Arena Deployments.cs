using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The deployables standing in a match and the rule of each kind: what it does to the bodies around it every update.
    public sealed class ArenaDeployments
    {
        // The gap left between the edge of the body and the deployable it puts down, in meters.
        const float PlaceGapMeters = 0.25f;

        public readonly List<ArenaPlacedDeployable> ListPlaced;
        // Counts every deployable put down in the match, so each world marker has its own name.
        private int PlacedCount;

        public ArenaDeployments()
        {
            ListPlaced = new List<ArenaPlacedDeployable>();
            PlacedCount = 0;
        }

        // Puts the deployable on the ground in front of the body, facing where the body faces, and the team pays its cost.
        // Null when the body is dead or the team cannot pay.
        public ArenaPlacedDeployable Place(ArenaFighter Placer, ArenaTeam Team, ArenaDeployable Deployable)
        {
            if (Placer.IsDead() || Team.Points < Deployable.Cost)
            {
                return null;
            }

            PlayerCharacter Body = Placer.Character;
            MapInfo Chunk = Body.SharedMapContex.CurrentMapInfo;
            float Yaw = ThirdPersonRig.YawOf(Body.RotationMatrix);
            float Distance = PhysicsManager.CharacterRadius + (Deployable.LengthMeters * 0.5f + PlaceGapMeters) * PracticeMath.UnitsPerMeter;
            Vector3 Feet = Body.Position + new Vector3(MathF.Sin(Yaw) * Distance, MathF.Cos(Yaw) * Distance, 0f);
            Feet.Z = Body.Movement.TownGround(Feet.X, Feet.Y).Height;

            Team.Points -= Deployable.Cost;
            PlacedCount++;
            ArenaPlacedDeployable Placed = new ArenaPlacedDeployable(Deployable, Team, Chunk, Feet, Yaw, "Arena " + Deployable.Name + " " + PlacedCount);
            Chunk.LooseFurniture.Add(Placed.Piece);
            if (Placed.Marker != null)
            {
                Chunk.ListMarker.Add(Placed.Marker);
            }

            ListPlaced.Add(Placed);
            return Placed;
        }

        public int CountPlacedBy(ArenaTeam Team)
        {
            int Count = 0;
            foreach (ArenaPlacedDeployable ActivePlaced in ListPlaced)
            {
                if (ActivePlaced.Team == Team)
                {
                    Count++;
                }
            }

            return Count;
        }

        public void Update(double Seconds, ArenaFight Fight)
        {
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                ActiveFighter.Character.Movement.ZoneSpeedMultiplier = 1f;
                ActiveFighter.SeenByEnemyRadar = false;
            }

            TakeSwings(Fight);
            for (int P = ListPlaced.Count - 1; P >= 0; P--)
            {
                ArenaPlacedDeployable ActivePlaced = ListPlaced[P];
                if (ActivePlaced.Deployable.LifetimeSeconds > 0f)
                {
                    ActivePlaced.LifetimeRemaining -= Seconds;
                }

                if (ActivePlaced.IsDestroyed() || (ActivePlaced.Deployable.LifetimeSeconds > 0f && ActivePlaced.LifetimeRemaining <= 0d))
                {
                    Remove(ActivePlaced, Fight);
                    continue;
                }

                ActivePlaced.PulseRemaining = Math.Max(0d, ActivePlaced.PulseRemaining - Seconds);
                bool IsSpent = false;
                switch (ActivePlaced.Deployable.Kind)
                {
                    case ArenaDeployable.Kinds.Turret:
                        StrikeNearestEnemy(ActivePlaced, Fight);
                        break;

                    case ArenaDeployable.Kinds.Mine:
                        IsSpent = BlastNearEnemies(ActivePlaced, Fight);
                        break;

                    case ArenaDeployable.Kinds.SpikeTrap:
                    case ArenaDeployable.Kinds.FireWall:
                        HurtEnemiesOnIt(ActivePlaced, Fight);
                        break;

                    case ArenaDeployable.Kinds.Radar:
                        RevealEnemies(ActivePlaced, Fight);
                        break;

                    case ArenaDeployable.Kinds.SupplyDepot:
                        HealAllies(ActivePlaced, Fight);
                        break;

                    case ArenaDeployable.Kinds.SpeedStrip:
                        SpeedUpAllies(ActivePlaced, Fight);
                        break;

                    case ArenaDeployable.Kinds.JumpPad:
                        LaunchBodiesOnIt(ActivePlaced, Fight);
                        break;

                    case ArenaDeployable.Kinds.Wall:
                        break;
                }

                if (IsSpent)
                {
                    Remove(ActivePlaced, Fight);
                }
            }
        }

        // Takes everything off the ground, when the match is over.
        public void Clear(ArenaFight Fight)
        {
            for (int P = ListPlaced.Count - 1; P >= 0; P--)
            {
                Remove(ListPlaced[P], Fight);
            }
        }

        // Each swing that reached its impact also breaks into the enemy deployables its arc reaches.
        private void TakeSwings(ArenaFight Fight)
        {
            foreach (ArenaFighter Attacker in Fight.ListImpact)
            {
                foreach (ArenaPlacedDeployable StruckPlaced in ListPlaced)
                {
                    if (!StruckPlaced.CanBeStruck() || StruckPlaced.Team.Name == Attacker.Team)
                    {
                        continue;
                    }

                    if (ArenaSwingArc.ReachesPoint(Attacker.Character, Attacker.Weapon, StruckPlaced.GetWorldPosition(), StruckPlaced.GetRadius()))
                    {
                        StruckPlaced.HitPoints -= Math.Max(1, Attacker.Weapon.Damage + Attacker.AuraDamageBonus);
                    }
                }
            }
        }

        private void StrikeNearestEnemy(ArenaPlacedDeployable Turret, ArenaFight Fight)
        {
            if (Turret.PulseRemaining > 0d)
            {
                return;
            }

            ArenaFighter NearestEnemy = null;
            float NearestDistanceSquared = float.MaxValue;
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                if (!IsEnemy(Turret, ActiveFighter) || !Turret.IsInRange(ActiveFighter.Character))
                {
                    continue;
                }

                float DistanceSquared = Turret.GetDistanceSquared(ActiveFighter.Character);
                if (DistanceSquared < NearestDistanceSquared)
                {
                    NearestEnemy = ActiveFighter;
                    NearestDistanceSquared = DistanceSquared;
                }
            }

            if (NearestEnemy == null)
            {
                return;
            }

            Fight.Hurt(NearestEnemy, Math.Max(1, Turret.Deployable.Damage - NearestEnemy.AuraDamageReduction));
            Turret.PulseRemaining = Turret.Deployable.PulseSeconds;
        }

        // When an enemy comes within range, every enemy within range takes the blast. True when the mine went off.
        private bool BlastNearEnemies(ArenaPlacedDeployable Mine, ArenaFight Fight)
        {
            List<ArenaFighter> ListBlasted = new List<ArenaFighter>();
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                if (IsEnemy(Mine, ActiveFighter) && Mine.IsInRange(ActiveFighter.Character))
                {
                    ListBlasted.Add(ActiveFighter);
                }
            }

            foreach (ArenaFighter BlastedFighter in ListBlasted)
            {
                Fight.Hurt(BlastedFighter, Math.Max(1, Mine.Deployable.Damage - BlastedFighter.AuraDamageReduction));
            }

            return ListBlasted.Count > 0;
        }

        private void HurtEnemiesOnIt(ArenaPlacedDeployable Trap, ArenaFight Fight)
        {
            if (Trap.PulseRemaining > 0d)
            {
                return;
            }

            bool HurtAny = false;
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                if (IsEnemy(Trap, ActiveFighter) && Trap.IsUnder(ActiveFighter.Character))
                {
                    Fight.Hurt(ActiveFighter, Math.Max(1, Trap.Deployable.Damage - ActiveFighter.AuraDamageReduction));
                    HurtAny = true;
                }
            }

            if (HurtAny)
            {
                Trap.PulseRemaining = Trap.Deployable.PulseSeconds;
            }
        }

        private void RevealEnemies(ArenaPlacedDeployable Radar, ArenaFight Fight)
        {
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                if (IsEnemy(Radar, ActiveFighter) && Radar.IsInRange(ActiveFighter.Character))
                {
                    ActiveFighter.SeenByEnemyRadar = true;
                }
            }
        }

        private void HealAllies(ArenaPlacedDeployable Depot, ArenaFight Fight)
        {
            if (Depot.PulseRemaining > 0d)
            {
                return;
            }

            Depot.PulseRemaining = Depot.Deployable.PulseSeconds;
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                if (IsAlly(Depot, ActiveFighter) && Depot.IsInRange(ActiveFighter.Character))
                {
                    PlayerCharacter Body = ActiveFighter.Character;
                    Body.CurrentHP = Math.Min(Body.MaxHP, Body.CurrentHP + Depot.Deployable.Healing);
                }
            }
        }

        private void SpeedUpAllies(ArenaPlacedDeployable Strip, ArenaFight Fight)
        {
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                CharacterMovement Movement = ActiveFighter.Character.Movement;
                if (IsAlly(Strip, ActiveFighter) && Strip.IsUnder(ActiveFighter.Character))
                {
                    Movement.ZoneSpeedMultiplier = Math.Max(Movement.ZoneSpeedMultiplier, Strip.Deployable.SpeedMultiplier);
                }
            }
        }

        // Any living body that steps on the pad is thrown up, whichever team it is on.
        private void LaunchBodiesOnIt(ArenaPlacedDeployable Pad, ArenaFight Fight)
        {
            foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
            {
                PlayerCharacter Body = ActiveFighter.Character;
                if (ActiveFighter.IsDead() || Body.Movement.Jumping.Airborne || !Body.Movement.PhysicsDriven || !Pad.IsUnder(Body))
                {
                    continue;
                }

                Body.Movement.Physics.Launch(Body, Pad.Deployable.LaunchMetersPerSecond * PracticeMath.UnitsPerMeter);
            }
        }

        private void Remove(ArenaPlacedDeployable Placed, ArenaFight Fight)
        {
            Placed.Chunk.LooseFurniture.Remove(Placed.Piece);
            if (Placed.Marker != null)
            {
                Placed.Chunk.ListMarker.Remove(Placed.Marker);
                foreach (ArenaFighter ActiveFighter in Fight.ListFighter)
                {
                    CharacterBelief Belief = ActiveFighter.Character.AI.Belief;
                    if (Belief == null)
                    {
                        continue;
                    }

                    BelievedObject KnownMarker = Belief.FindObject(Placed.Marker.Name);
                    if (KnownMarker != null)
                    {
                        Belief.ListObject.Remove(KnownMarker);
                    }
                }
            }

            ListPlaced.Remove(Placed);
        }

        private static bool IsEnemy(ArenaPlacedDeployable Placed, ArenaFighter Fighter)
        {
            return !Fighter.IsDead() && Fighter.Team != Placed.Team.Name;
        }

        private static bool IsAlly(ArenaPlacedDeployable Placed, ArenaFighter Fighter)
        {
            return !Fighter.IsDead() && Fighter.Team == Placed.Team.Name;
        }
    }
}
