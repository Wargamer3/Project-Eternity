using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The zones of a spell its user moves as it Sustains it, as a rolling orb of water: where they can go, what they carry, and where the AI takes them.
    // Points are in the frame of the spell user's chunk.
    public static class MovingZoneRules
    {
        // The AI looks for a destination in this many directions, every 5 feet.
        private const int AIDirectionCount = 16;
        // A creature the AI would rather leave out of the zone counts as this many of those it aims at.
        private const int AISparedWeight = 2;

        // The middle of the spell's zone.
        public static Vector3 GetCenter(ActiveSpell MovedSpell)
        {
            return MovedSpell.ListZone[0].GetArea(CombatFrame.FrameOf(MovedSpell.SpellUser)).Origin;
        }

        // True when the zone can go from its center to the point: no farther than it moves, with nothing solid in its way, and within the spell's range when it must
        // stay in it.
        public static bool CanMoveTo(ActiveSpell MovedSpell, Vector3 Center, Vector3 Point)
        {
            Vector3 Offset = Point - Center;
            Offset.Z = 0f;
            if (Offset.Length() > PracticeMath.ToUnits(MovedSpell.SustainRules.ZoneMoveFeet) + .01f)
            {
                return false;
            }

            Vector3 SpellUserOffset = Point - MovedSpell.SpellUser.Position;
            SpellUserOffset.Z = 0f;
            float RangeUnits = PracticeMath.ToUnits(MovedSpell.RangeFeet + .5f) + MovedSpell.SpellUser.CreatureSize.GetSpaceRadiusUnits();
            if (MovedSpell.SustainRules.StaysInRange && SpellUserOffset.Length() > RangeUnits)
            {
                return false;
            }

            Vector3 Rise = new Vector3(0f, 0f, PhysicsManager.CharacterLength * .5f);
            return Offset.LengthSquared() < .01f || !RangedCover.IsLineObstructed(CombatFrame.FrameOf(MovedSpell.SpellUser), Center + Rise, Point + Rise);
        }

        // Moves the zones the spell placed so their center is at the point, with the creatures they carry. Returns the area the move acts on: all the zone passed
        // over, or where it stopped.
        public static SpellDamageArea MoveZones(Skirmish Fight, ActiveSpell MovedSpell, Vector3 Point)
        {
            Vector3 Center = GetCenter(MovedSpell);
            Vector3 Offset = Point - Center;
            List<PlayerCharacter> ListCarried = GetCarriedCreatures(Fight, MovedSpell);
            foreach (SpellZone OwnZone in MovedSpell.ListZone)
            {
                if (OwnZone.IsPlaced())
                {
                    OwnZone.MoveBy(Offset);
                    OwnZone.TakeCreaturesInside(Fight);
                }
            }

            Vector3 FlatOffset = new Vector3(Offset.X, Offset.Y, 0f);
            int Steps = Convert.ToInt32(FlatOffset.Length() / PracticeMath.ToUnits(5f));
            OverworldEncounter Encounter = MovedSpell.SpellUser.Combat.CombatEncounter;
            if (Encounter != null)
            {
                foreach (PlayerCharacter CarriedCreature in ListCarried)
                {
                    Encounter.ForceCombatantMovement(MovedSpell.SpellUser, CarriedCreature, FlatOffset, Steps, false, null);
                }
            }

            return GetActedArea(MovedSpell, MovedSpell.ListZone[0].GetArea(CombatFrame.FrameOf(MovedSpell.SpellUser)), Center);
        }

        // The zones of the spell that drift go away from its user, as a poisonous cloud. What they come over didn't enter them.
        public static void DriftZones(Skirmish Fight, ActiveSpell DriftingSpell)
        {
            foreach (SpellZone OwnZone in DriftingSpell.ListZone)
            {
                if (OwnZone.DriftFeet == 0 || !OwnZone.IsPlaced())
                {
                    continue;
                }

                Vector3 Away = OwnZone.GetArea(CombatFrame.FrameOf(DriftingSpell.SpellUser)).Origin - DriftingSpell.SpellUser.Position;
                Away.Z = 0f;
                if (Away.LengthSquared() > .01f)
                {
                    OwnZone.MoveBy(Vector3.Normalize(Away) * PracticeMath.ToUnits(OwnZone.DriftFeet));
                    OwnZone.TakeCreaturesInside(Fight);
                }
            }
        }

        // The area a move that ends at the area acts on, from where its center was.
        private static SpellDamageArea GetActedArea(ActiveSpell MovedSpell, SpellDamageArea ReachedArea, Vector3 PreviousCenter)
        {
            if (MovedSpell.SustainRules.ActsAlongTheWay)
            {
                return ReachedArea.CreateSwept(PreviousCenter);
            }

            return ReachedArea;
        }

        // The creatures standing in the zone that hold the condition it carries along.
        private static List<PlayerCharacter> GetCarriedCreatures(Skirmish Fight, ActiveSpell MovedSpell)
        {
            List<PlayerCharacter> ListCarried = new List<PlayerCharacter>();
            string CarriedCondition = MovedSpell.SustainRules.CarriedCondition;
            if (CarriedCondition.Length == 0)
            {
                return ListCarried;
            }

            SpellDamageArea ZoneArea = MovedSpell.ListZone[0].GetArea(CombatFrame.FrameOf(MovedSpell.SpellUser));
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                // The area of the spell catches a creature whose space it only touches.
                bool IsCaught = MovedSpell.ListZone[0].Contains(Fight, Combatant) || ZoneArea.Contains(Combatant);
                foreach (ActiveCondition HeldCondition in Combatant.Combat.Conditions)
                {
                    if (IsCaught && HeldCondition.Name == CarriedCondition && HeldCondition.OriginSpell == MovedSpell && !ListCarried.Contains(Combatant))
                    {
                        ListCarried.Add(Combatant);
                    }
                }
            }

            return ListCarried;
        }

        // Where the AI moves the zone: the reachable point whose move acts on the most hostiles, without the creatures it spares, then the one that brings the zone
        // nearest a hostile. False when no point is better than where the zone is.
        public static bool FindAIDestination(Skirmish Fight, ActiveSpell MovedSpell, out Vector3 Destination)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            MovedSpell.SourceCastableSpell.PrepareMoment(MovedSpell, null, LifeSimRequirement.SpellZoneMovedRequirementName);
            bool HasDestination = FindPreparedAIDestination(Fight, MovedSpell, out Destination);
            SpellCasts.EndNestedCast();
            return HasDestination;
        }

        // How many hostiles the best move of the zone acts on for the AI, less those it would rather spare.
        public static int GetAIMoveValue(Skirmish Fight, ActiveSpell MovedSpell)
        {
            Vector3 Destination;
            FindAIDestination(Fight, MovedSpell, out Destination);
            SpellDamageArea ZoneArea = MovedSpell.ListZone[0].GetArea(CombatFrame.FrameOf(MovedSpell.SpellUser));
            return GetAIValue(Fight, MovedSpell, GetActedArea(MovedSpell, ZoneArea.CreateMoved(Destination - ZoneArea.Origin), ZoneArea.Origin));
        }

        private static bool FindPreparedAIDestination(Skirmish Fight, ActiveSpell MovedSpell, out Vector3 Destination)
        {
            MapInfo Frame = CombatFrame.FrameOf(MovedSpell.SpellUser);
            SpellDamageArea ZoneArea = MovedSpell.ListZone[0].GetArea(Frame);
            Vector3 Center = ZoneArea.Origin;
            Destination = Center;
            int BestValue = GetAIValue(Fight, MovedSpell, ZoneArea);
            float BestDistance = GetAINearestHostileDistance(Fight, MovedSpell, Center);
            bool HasDestination = false;
            foreach (Vector3 Point in GetAIPoints(Fight, MovedSpell, Center, Frame))
            {
                if (!CanMoveTo(MovedSpell, Center, Point))
                {
                    continue;
                }

                int Value = GetAIValue(Fight, MovedSpell, GetActedArea(MovedSpell, ZoneArea.CreateMoved(Point - Center), Center));
                float Distance = GetAINearestHostileDistance(Fight, MovedSpell, Point);
                if (Value > BestValue || (Value == BestValue && Distance < BestDistance - 1f))
                {
                    BestValue = Value;
                    BestDistance = Distance;
                    Destination = Point;
                    HasDestination = true;
                }
            }

            return HasDestination;
        }

        // The points the AI looks at: around the center every 5 feet, and as far as the zone moves toward each creature, no farther than onto it.
        private static List<Vector3> GetAIPoints(Skirmish Fight, ActiveSpell MovedSpell, Vector3 Center, MapInfo Frame)
        {
            List<Vector3> ListPoint = new List<Vector3>();
            int MoveFeet = MovedSpell.SustainRules.ZoneMoveFeet;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                Vector3 Offset = CombatFrame.PositionIn(Combatant, Frame) - Center;
                Offset.Z = 0f;
                float Distance = Offset.Length();
                if (Combatant.CurrentHP > 0 && Distance > .1f)
                {
                    ListPoint.Add(Center + Offset * (Math.Min(Distance, PracticeMath.ToUnits(MoveFeet)) / Distance));
                }
            }

            for (int F = 5; F <= MoveFeet; F += 5)
            {
                for (int D = 0; D < AIDirectionCount; D++)
                {
                    float Angle = D * MathHelper.TwoPi / AIDirectionCount;
                    ListPoint.Add(Center + new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * PracticeMath.ToUnits(F));
                }
            }

            for (int P = 0; P < ListPoint.Count; P++)
            {
                ListPoint[P] = new Vector3(ListPoint[P].X, ListPoint[P].Y, CombatFrame.GetStandingHeight(Frame, ListPoint[P]));
            }

            return ListPoint;
        }

        private static int GetAIValue(Skirmish Fight, ActiveSpell MovedSpell, SpellDamageArea ActedArea)
        {
            int Value = 0;
            foreach (PlayerCharacter ReachedCreature in MovedSpell.SourceCastableSpell.GetCreaturesIn(Fight, ActedArea))
            {
                if (Fight.Relations.IsHostile(MovedSpell.SpellUser, ReachedCreature))
                {
                    Value++;
                }
                else
                {
                    Value -= AISparedWeight;
                }
            }

            return Value;
        }

        private static float GetAINearestHostileDistance(Skirmish Fight, ActiveSpell MovedSpell, Vector3 Point)
        {
            float Nearest = float.MaxValue;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(MovedSpell.SpellUser, Combatant))
                {
                    Nearest = Math.Min(Nearest, Vector3.Distance(CombatFrame.PositionIn(Combatant, CombatFrame.FrameOf(MovedSpell.SpellUser)), Point));
                }
            }

            return Nearest;
        }
    }
}
