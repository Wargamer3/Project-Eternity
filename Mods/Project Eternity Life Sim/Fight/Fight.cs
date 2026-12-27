using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class FightStand
    {
        public static void WeaponBand(PlayerCharacter Character, out float Near, out float Far)
        {
            Near = 2f;
            Far = 2f;
            Weapon Weapon;
            if (Character == null)
            {
                Weapon = null;
            }
            else
            {
                Weapon = Character.Combat.EquippedWeapon();
            }
            if (Weapon == null)
            {
                return;
            }

            if (Weapon.NearRange > 0f)
            {
                Near = Weapon.NearRange;
            }

            if (Weapon.FarRange > 0f)
            {
                Far = Weapon.FarRange;
            }

            if (Far < Near)
            {
                Far = Near;
            }
        }

        public static CombatTaste TasteOf(PlayerCharacter Character)
        {
            if (Character == null || Character.Combat.Tactics.Posture == CombatTactics.Postures.Charge)
            {
                return CombatTaste.Close;
            }

            foreach (Personality ActivePersonality in Character.AI.ListPersonality)
            {
                if (ActivePersonality.HasCombatTaste)
                {
                    return ActivePersonality.Taste;
                }
            }

            return CombatTaste.Close;
        }

        // The point at the distance from the target, on the side of the mover or as close to it as no other creature's space covers, nothing of a dungeon stands and the
        // target sees, so no wall is between them. When every such point around the target is taken, as in a narrow street, the mover takes the next ring out, behind the others.
        // The point is in the frame of the mover's chunk.
        public static Vector3 FreePoint(PlayerCharacter Self, PlayerCharacter Target, float Distance)
        {
            Vector3 TargetPosition = CombatFrame.PositionSeenBy(Self, Target);
            Vector3 Ideal = Point(Self, TargetPosition, Distance);
            OverworldEncounter Encounter = Self.Combat.CombatEncounter;
            MapInfo Frame = CombatFrame.FrameOf(Self);
            if (Encounter == null || (!Encounter.IsInOtherSpace(Self, Ideal) && !WorldStream.DungeonPlaces.IsFurnished(Frame, Ideal) && !WorldStream.DungeonPlaces.IsHidden(Target, Frame, Ideal)))
            {
                return Ideal;
            }

            float RingStep = 2f * Self.CreatureSize.GetSpaceRadiusUnits();
            for (int R = 0; R < 3; R++)
            {
                Vector3 Offset = Point(Self, TargetPosition, Distance + R * RingStep) - TargetPosition;
                // Turns 30 degrees at a time to each side, up to the far side of the target.
                for (int T = 0; T <= 6; T++)
                {
                    for (int S = -1; S <= 1; S += 2)
                    {
                        float Angle = MathHelper.ToRadians(30f * T * S);
                        float Cosine = (float)Math.Cos(Angle);
                        float Sine = (float)Math.Sin(Angle);
                        Vector3 TurnedPoint = TargetPosition + new Vector3(Offset.X * Cosine - Offset.Y * Sine, Offset.X * Sine + Offset.Y * Cosine, 0f);
                        if (!Encounter.IsInOtherSpace(Self, TurnedPoint) && !WorldStream.DungeonPlaces.IsFurnished(Frame, TurnedPoint)
                            && RangedCover.HasClearSight(Target, CombatFrame.PointForCreature(Target, TurnedPoint, Frame)))
                        {
                            return TurnedPoint;
                        }
                    }
                }
            }

            return Ideal;
        }

        // True when a body can stand at the point beside the target: nothing of a dungeon stands there, and no wall is between them nor right behind it. The point is in the frame
        // of the chunk of the one that goes there.
        public static bool IsOpenBeside(PlayerCharacter Self, PlayerCharacter Target, Vector3 Place)
        {
            MapInfo Frame = CombatFrame.FrameOf(Self);
            Vector3 FromTarget = Place - CombatFrame.PositionSeenBy(Self, Target);
            FromTarget.Z = 0f;
            Vector3 PastPlace = Place;
            if (FromTarget.LengthSquared() > .001f)
            {
                PastPlace += Vector3.Normalize(FromTarget) * NavMeshLimits.AgentRadius;
            }

            return !WorldStream.DungeonPlaces.IsFurnished(Frame, Place) && !WorldStream.DungeonPlaces.IsHidden(Target, Frame, PastPlace)
                && RangedCover.HasClearSight(Target, CombatFrame.PointForCreature(Target, PastPlace, Frame));
        }

        public static Vector3 Point(PlayerCharacter Self, Vector3 Target, float Distance)
        {
            Vector3 Offset = Self.Position - Target;
            Offset.Z = 0f;
            if (Offset.LengthSquared() < 0.001f)
            {
                Offset = Vector3.UnitY;
            }

            Offset.Normalize();
            return Target + Offset * Distance;
        }

        public static Vector3 Choose(PlayerCharacter Self, PlayerCharacter Target)
        {
            WeaponBand(Self, out float Near, out float Far);
            return Choose(Self, Target, Near, Far);
        }

        // Near and Far are weapon ranges in meters. The stand keeps a navigation agent radius inside the range, since a walk ends within a unit of its goal,
        // and never comes closer than adjacent to the target: no creature ends a move in another's space. In an encounter it takes the first spot around the target
        // that no other creature's space covers, from the side of the mover.
        public static Vector3 Choose(PlayerCharacter Self, PlayerCharacter Target, float Near, float Far)
        {
            Vector3 TargetPosition = CombatFrame.PositionSeenBy(Self, Target);
            CombatTaste Taste = TasteOf(Self);
            float Distance = Personality.FightDistance(Taste, Near, Far) * PracticeMath.UnitsPerMeter - NavMeshLimits.AgentRadius;
            Distance = Math.Max(Distance, OverworldEncounter.GetAdjacentDistanceUnits(Self, Target));
            Vector3 Ideal = FreePoint(Self, Target, Distance);
            if (Taste == CombatTaste.Hide)
            {
                Vector3 Cover;
                if (TryTag(Self, "Cover", TargetPosition, Far * PracticeMath.UnitsPerMeter, out Cover))
                {
                    return Cover;
                }
            }

            if (Taste == CombatTaste.BehindTheirLines)
            {
                Vector3 Flank;
                if (TryTag(Self, "Flank", TargetPosition, float.MaxValue, out Flank))
                {
                    return Flank;
                }
            }

            return Ideal;
        }

        static bool TryTag(PlayerCharacter Self, string Tag, Vector3 Target, float Limit, out Vector3 Point)
        {
            Point = Vector3.Zero;
            if (Self == null || Self.AI.Belief == null)
            {
                return false;
            }

            bool Found = false;
            float Best = float.MaxValue;
            foreach (BelievedObject KnownObject in Self.AI.Belief.ListObject)
            {
                if (KnownObject.Tag != Tag)
                {
                    continue;
                }

                if (Vector3.Distance(KnownObject.LocalPosition, Target) > Limit)
                {
                    continue;
                }

                float Distance = Vector3.Distance(KnownObject.LocalPosition, Self.Position);
                if (Distance < Best)
                {
                    Best = Distance;
                    Point = KnownObject.LocalPosition;
                    Found = true;
                }
            }

            return Found;
        }
    }

    public class IncapacitatedStep : LifeSimStep
    {

        public override Pose PoseNeeded => Pose.Incapacitated;

        public override Pose PoseLeft => Pose.Incapacitated;
        public IncapacitatedStep(PlayerCharacter Owner)
            : base("Incapacitated", Owner, 1)
        {
        }

        public override bool Update(GameTime gameTime)
        {
            return true;
        }

        protected override AutomatedAction Copy()
        {
            return new IncapacitatedStep(Owner);
        }
    }
}
