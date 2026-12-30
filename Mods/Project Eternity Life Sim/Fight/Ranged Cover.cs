using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class RangedCoverRule
    {
        public static RangedCoverRule Active;

        // OpenPoints: how many points of the target's body nothing hides, out of SightBody.PointCount.
        public abstract int GetObjectArmorBonus(int OpenPoints);
        public abstract int GetCreatureArmorBonus(int SizeDifference);
    }

    public readonly struct RangedCover
    {
        public const int LesserCoverBonus = 1;
        internal readonly bool Blocked;
        internal readonly int ArmorBonus;
        // What is left of the bonus for an attack that goes through the creatures in the way.
        public readonly int FixedArmorBonus;
        // A barrier on the line stops the ammunition of physical ranged attacks, and gives a thrown weapon this circumstance penalty, as a wall of wind.
        internal readonly bool StopsAmmunition;
        internal readonly int ThrownWeaponPenalty;
        // The circumstance penalty of every ranged attack along the line, and the one of those made with a weapon, as in a storm.
        public readonly int ShotPenalty;
        public readonly int WeaponShotPenalty;

        // The bonus of a cover some degrees lower: greater cover (4) counts as standard cover (2), which counts as lesser cover (1), which counts for nothing.
        public static int GetLoweredBonus(int CoverBonus, int Degrees)
        {
            for (int D = 0; D < Degrees; D++)
            {
                CoverBonus /= 2;
            }

            return CoverBonus;
        }

        internal RangedCover(bool Blocked, int ArmorBonus)
            : this(Blocked, ArmorBonus, ArmorBonus, false, 0)
        {
        }

        public RangedCover(bool Blocked, int ArmorBonus, int FixedArmorBonus, bool StopsAmmunition, int ThrownWeaponPenalty)
            : this(Blocked, ArmorBonus, FixedArmorBonus, StopsAmmunition, ThrownWeaponPenalty, 0, 0)
        {
        }

        public RangedCover(bool Blocked, int ArmorBonus, int FixedArmorBonus, bool StopsAmmunition, int ThrownWeaponPenalty, int ShotPenalty, int WeaponShotPenalty)
        {
            this.ShotPenalty = ShotPenalty;
            this.WeaponShotPenalty = WeaponShotPenalty;
            this.FixedArmorBonus = FixedArmorBonus;
            this.Blocked = Blocked;
            this.ArmorBonus = ArmorBonus;
            this.StopsAmmunition = StopsAmmunition;
            this.ThrownWeaponPenalty = ThrownWeaponPenalty;
        }

        // True when nothing solid stands between the eyes of the viewer and the point, such as a space a spell user sees and teleports to, and no barrier of its
        // fight it can't see through, as a wall of ice; or when the viewer sees the point through the eyes of a barrier it raised, as a wall of flesh. Like a measure
        // of cover, a field without ground or without a cover rule blocks nothing. The point is in the frame of the viewer's chunk. A point in a neighboring chunk is
        // checked against that chunk's solids too.
        public static bool HasClearSight(PlayerCharacter Viewer, Vector3 Point)
        {
            return HasDirectSight(Viewer, Point) || SeesThroughBarrierEyes(Viewer, Point) || SeesFromViewpoint(Viewer, Point);
        }

        private static bool HasDirectSight(PlayerCharacter Viewer, Vector3 Point)
        {
            MapInfo Area = Viewer.SharedMapContex.CurrentMapInfo;
            if (Area == null || RangedCoverRule.Active == null)
            {
                return true;
            }

            if (Viewer.ActiveSpells.HasMutedSenses() || IsSightBarred(Viewer, Point))
            {
                return false;
            }

            Vector3 Shift = ChunkOrigin.Shift(Area);
            Vector3 Eyes = GetEyes(Viewer, ChunkOrigin.ModelWorld(Viewer.Position, Shift), Area);
            Vector3 Center = ChunkOrigin.ModelWorld(Point, Shift) + Vector3.Up * (PhysicsManager.CharacterLength * .5f);
            return !IsObstructed(GetChunksAlong(Area, ChunkCross.At(Center.X, Center.Z), Eyes, Center), Eyes, Center);
        }

        // True when a barrier of the viewer's fight it can't see through stands on its way to the point, in the frame of its chunk.
        private static bool IsSightBarred(PlayerCharacter Viewer, Vector3 Point)
        {
            if (Viewer.Combat.CombatEncounter == null)
            {
                return false;
            }

            MapInfo Area = Viewer.SharedMapContex.CurrentMapInfo;
            CreatureVision.Visions Vision = CreatureVision.GetVision(Viewer);
            foreach (SpellBarrier StandingBarrier in Viewer.Combat.CombatEncounter.Fight.GetSpellBarriers())
            {
                if (IllusionExamination.IsDisbelieved(StandingBarrier.SourceSpell, Viewer))
                {
                    continue;
                }

                Vector3 From = StandingBarrier.ToBarrierFrame(Viewer.Position, Area) + SpellBarrier.LineRise;
                Vector3 To = StandingBarrier.ToBarrierFrame(Point, Area) + SpellBarrier.LineRise;
                if (StandingBarrier.GetSightAcross(Vision, From, To) == SpellBarrierForm.Sights.Opaque)
                {
                    return true;
                }
            }

            return false;
        }

        // True when the viewer sees some of the creature's body, as a head above a wall. Like HasClearSight for a point.
        public static bool HasSightOf(PlayerCharacter Viewer, PlayerCharacter Creature)
        {
            MapInfo Area = Viewer.SharedMapContex.CurrentMapInfo;
            if (Area == null || RangedCoverRule.Active == null)
            {
                return true;
            }

            Vector3 Place = CombatFrame.PositionSeenBy(Viewer, Creature);
            if (!Viewer.ActiveSpells.HasMutedSenses() && !IsSightBarred(Viewer, Place))
            {
                Vector3 Shift = ChunkOrigin.Shift(Area);
                Vector3 Eyes = GetEyes(Viewer, ChunkOrigin.ModelWorld(Viewer.Position, Shift), Area);
                if (IsBodyInSight(GetSeenBody(Creature, ChunkOrigin.ModelWorld(Place, Shift), Area), Area, Eyes))
                {
                    return true;
                }
            }

            return SeesThroughBarrierEyes(Viewer, Place) || SeesFromViewpoint(Viewer, Place);
        }

        // True when something of the creature's body can be reached from the point, as by a blast, in the frame of the chunk given: neither the solids of the world nor a
        // barrier of its fight, as a wall of force, hide it completely.
        public static bool IsReachedFrom(Vector3 Point, MapInfo Frame, PlayerCharacter Creature)
        {
            if (Frame == null || RangedCoverRule.Active == null)
            {
                return true;
            }

            if (Creature.Combat.CombatEncounter != null)
            {
                foreach (SpellBarrier StandingBarrier in Creature.Combat.CombatEncounter.Fight.GetSpellBarriers())
                {
                    Vector3 From = StandingBarrier.ToBarrierFrame(Point, Frame) + SpellBarrier.LineRise;
                    Vector3 To = StandingBarrier.ToBarrierFrame(Creature.Position, CombatFrame.FrameOf(Creature)) + SpellBarrier.LineRise;
                    if (StandingBarrier.Form.BlocksEffect && StandingBarrier.GetCrossedSection(From, To) != null)
                    {
                        return false;
                    }
                }
            }

            Vector3 Shift = ChunkOrigin.Shift(Frame);
            Vector3 Origin = ChunkOrigin.ModelWorld(Point, Shift) + Vector3.Up * (PhysicsManager.CharacterLength * .5f);
            return IsBodyInSight(GetSeenBody(Creature, ChunkOrigin.ModelWorld(CombatFrame.PositionIn(Creature, Frame), Shift), Frame), Frame, Origin);
        }

        private static bool IsBodyInSight(SightBody Body, MapInfo Area, Vector3 SeenFrom)
        {
            foreach (Vector3 BodyPoint in Body.GetPoints(SeenFrom))
            {
                if (!IsObstructed(GetChunksAlong(Area, ChunkCross.At(BodyPoint.X, BodyPoint.Z), SeenFrom, BodyPoint), SeenFrom, BodyPoint))
                {
                    return true;
                }
            }

            return false;
        }

        // True when nothing stands between the middle of the creature and that of a body at the point, for one that would walk or fight there: a low wall is in the way.
        public static bool IsWayOpen(PlayerCharacter Creature, Vector3 Point)
        {
            MapInfo Area = Creature.SharedMapContex.CurrentMapInfo;
            if (Area == null || RangedCoverRule.Active == null)
            {
                return true;
            }

            return !IsSightBarred(Creature, Point) && !IsLineObstructed(Area, Creature.Position + SpellBarrier.LineRise, Point + SpellBarrier.LineRise);
        }

        // The eyes of a creature that looks or attacks from there, in the frame of the chunk given.
        private static Vector3 GetEyes(PlayerCharacter Viewer, Vector3 Feet, MapInfo Frame)
        {
            return GetBodyInRoom(SightBody.CreateLooking(Viewer, Feet), Frame).GetEyes();
        }

        private static SightBody GetSeenBody(PlayerCharacter Creature, Vector3 Feet, MapInfo Frame)
        {
            return GetBodyInRoom(SightBody.CreateSeen(Creature, Feet), Frame);
        }

        // A creature taller than a person stoops under a low ceiling, instead of having its head in the stones.
        private static SightBody GetBodyInRoom(SightBody Body, MapInfo Frame)
        {
            if (Body.GetTop() <= PhysicsManager.CharacterLength)
            {
                return Body;
            }

            float MiddleHeight = PhysicsManager.CharacterLength * .5f;
            Vector3 Middle = Body.GetFeet() + Vector3.Up * MiddleHeight;
            List<MapInfo> ListChunk = GetChunksAlong(Frame, null, Middle, Middle);
            Ray Upward = new Ray(Middle, Vector3.Up);
            float Reach = Body.GetTop() - MiddleHeight;
            bool HasCeiling = ChunkSolidQuery.TryRay(ListChunk, Upward, Reach, int.MaxValue, out ChunkSurfaceHit Ceiling) || ChunkSurfaceQuery.TryRay(ListChunk, Upward, Reach, out Ceiling);
            if (!HasCeiling)
            {
                return Body;
            }

            return Body.CreateStooping(MiddleHeight + Ceiling.Distance);
        }

        // True when the viewer sees the point, in the frame of its chunk, from a place its spell lets it look from.
        private static bool SeesFromViewpoint(PlayerCharacter Viewer, Vector3 Point)
        {
            foreach (SpellViewpoint ActiveViewpoint in Viewer.ActiveSpells.GetSeeingViewpoints())
            {
                MapInfo Frame = ActiveViewpoint.GetFrame();
                Vector3 SeenPoint = ChunkOrigin.Rebase(Point, CombatFrame.FrameOf(Viewer), Frame) + SpellBarrier.LineRise;
                if (Frame == null || !IsLineObstructed(Frame, ActiveViewpoint.GetEyes(), SeenPoint))
                {
                    return true;
                }
            }

            return false;
        }

        // True when a standing section of a barrier the viewer raised that it sees through, as a wall of flesh with eyes, sees the point: from just off the section on
        // the point's side, nothing solid of the world and no other barrier the viewer can't see through in between.
        private static bool SeesThroughBarrierEyes(PlayerCharacter Viewer, Vector3 Point)
        {
            MapInfo Area = Viewer.SharedMapContex.CurrentMapInfo;
            if (Area == null || RangedCoverRule.Active == null || Viewer.Combat.CombatEncounter == null)
            {
                return false;
            }

            CreatureVision.Visions Vision = CreatureVision.GetVision(Viewer);
            List<SpellBarrier> ListBarrier = Viewer.Combat.CombatEncounter.Fight.GetSpellBarriers();
            foreach (SpellBarrier EyedBarrier in ListBarrier)
            {
                if (!EyedBarrier.Form.SeesForSpellUser || EyedBarrier.SourceSpell.SpellUser != Viewer)
                {
                    continue;
                }

                Vector3 BarrierPoint = EyedBarrier.ToBarrierFrame(Point, Area) + SpellBarrier.LineRise;
                foreach (BarrierSection Section in EyedBarrier.ListSection)
                {
                    if (Section.IsDestroyed)
                    {
                        continue;
                    }

                    Vector3 Center = Section.GetCenter();
                    Vector3 Toward = BarrierPoint - Center;
                    Toward.Z = 0f;
                    if (Toward.LengthSquared() < .01f)
                    {
                        continue;
                    }

                    Vector3 Eye = Center + Vector3.Normalize(Toward) * (Section.ThicknessUnits * .5f + PracticeMath.ToUnits(1f));
                    if (EyedBarrier.GetCrossedSection(Eye, BarrierPoint) == null && !IsLineObstructed(EyedBarrier.Frame, Eye, BarrierPoint)
                        && !IsSightStoppedByOtherBarriers(ListBarrier, EyedBarrier, Vision, Eye, BarrierPoint))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsSightStoppedByOtherBarriers(List<SpellBarrier> ListBarrier, SpellBarrier EyedBarrier, CreatureVision.Visions Vision, Vector3 From, Vector3 To)
        {
            foreach (SpellBarrier OtherBarrier in ListBarrier)
            {
                if (OtherBarrier != EyedBarrier && OtherBarrier.GetSightAcross(Vision, OtherBarrier.ToBarrierFrame(From, EyedBarrier.Frame), OtherBarrier.ToBarrierFrame(To, EyedBarrier.Frame))
                    == SpellBarrierForm.Sights.Opaque)
                {
                    return true;
                }
            }

            return false;
        }

        internal static RangedCover Measure(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            return Measure(Attacker, Target, Attacker.Position, CombatFrame.FrameOf(Attacker), Attacker, null);
        }

        // The origin is a point in the frame of the chunk given, as where a thrown weapon struck before, and the origin creature the one whose eyes the attack comes from there,
        // null for a blast. The attacker and the target may stand in different chunks:
        // the line between them is checked against the solids and the creatures of both, then against the barriers of the attacker's fight, which can stop the line,
        // as a wall of force, or give cover across them, as a wall of thorns. The ignored barrier, as a bulwark whose limbs attack, counts for nothing; null for none.
        internal static RangedCover Measure(PlayerCharacter Attacker, PlayerCharacter Target, Vector3 OriginPosition, MapInfo OriginFrame, PlayerCharacter OriginCreature,
            SpellBarrier IgnoredBarrier)
        {
            return Measure(Attacker, Target, Target.Position, OriginPosition, OriginFrame, OriginCreature, IgnoredBarrier);
        }

        // The cover the creature would have from the observer at the place, in the frame of the creature's chunk, once it went there.
        public static RangedCover MeasureAt(PlayerCharacter Observer, PlayerCharacter Creature, Vector3 Place)
        {
            return Measure(Observer, Creature, Place, Observer.Position, CombatFrame.FrameOf(Observer), Observer, null);
        }

        private static RangedCover Measure(PlayerCharacter Attacker, PlayerCharacter Target, Vector3 TargetPosition, Vector3 OriginPosition, MapInfo OriginFrame,
            PlayerCharacter OriginCreature, SpellBarrier IgnoredBarrier)
        {
            RangedCover WorldCover = MeasureWorld(Target, TargetPosition, OriginPosition, OriginFrame, OriginCreature);
            if (WorldCover.Blocked || Attacker.Combat.CombatEncounter == null)
            {
                return WorldCover;
            }

            MapInfo TargetFrame = CombatFrame.FrameOf(Target);
            int FixedArmorBonus = WorldCover.FixedArmorBonus;
            bool StopsAmmunition = false;
            int ThrownWeaponPenalty = 0;
            foreach (SpellBarrier StandingBarrier in Attacker.Combat.CombatEncounter.Fight.GetSpellBarriers())
            {
                if (StandingBarrier.Shelters(Target))
                {
                    FixedArmorBonus = Math.Max(FixedArmorBonus, StandingBarrier.Form.ShelterCoverBonus);
                }

                Vector3 From = StandingBarrier.ToBarrierFrame(OriginPosition, OriginFrame) + SpellBarrier.LineRise;
                Vector3 To = StandingBarrier.ToBarrierFrame(TargetPosition, TargetFrame) + SpellBarrier.LineRise;
                if (StandingBarrier == IgnoredBarrier || StandingBarrier.GetCrossedSection(From, To) == null)
                {
                    continue;
                }

                if (StandingBarrier.Form.BlocksEffect)
                {
                    return new RangedCover(true, 0);
                }

                FixedArmorBonus = Math.Max(FixedArmorBonus, StandingBarrier.Form.CoverBonus);
                StopsAmmunition |= StandingBarrier.Form.StopsAmmunition;
                ThrownWeaponPenalty = Math.Max(ThrownWeaponPenalty, StandingBarrier.Form.ThrownWeaponPenalty);
            }

            int ShotPenalty = 0;
            int WeaponShotPenalty = 0;
            Vector3 SeenTargetPosition = CombatFrame.PointFromCreature(Target, TargetPosition, OriginFrame);
            foreach (SpellZone ActiveZone in Attacker.Combat.CombatEncounter.Fight.GetSpellZones())
            {
                if (ActiveZone.Shots != null && ActiveZone.IsCrossed(OriginPosition, SeenTargetPosition, OriginFrame))
                {
                    WeaponShotPenalty = Math.Max(WeaponShotPenalty, ActiveZone.Shots.AttackPenalty);
                    if (!ActiveZone.Shots.HindersOnlyWeapons)
                    {
                        ShotPenalty = Math.Max(ShotPenalty, ActiveZone.Shots.AttackPenalty);
                    }
                }

                // One that stands in a trench has cover from those outside it, and they from it.
                if (ActiveZone.Edge != null && ActiveZone.ContainsPoint(OriginPosition, OriginFrame) != ActiveZone.ContainsPoint(TargetPosition, TargetFrame))
                {
                    FixedArmorBonus = Math.Max(FixedArmorBonus, ActiveZone.Edge.CoverBonus);
                }
            }

            if (Target.Combat.HasFlag(ConditionRules.NoBonusesFlag))
            {
                return new RangedCover(false, 0, 0, StopsAmmunition, ThrownWeaponPenalty, ShotPenalty, WeaponShotPenalty);
            }

            // It leaves the cover it took by moving.
            if (TargetPosition != Target.Position)
            {
                return new RangedCover(false, Math.Max(WorldCover.ArmorBonus, FixedArmorBonus), FixedArmorBonus, StopsAmmunition, ThrownWeaponPenalty, ShotPenalty, WeaponShotPenalty);
            }

            Skirmish Fight = Attacker.Combat.CombatEncounter.Fight;
            int ArmorBonus = TakenCover.GetRaisedBonus(Fight, Target, Math.Max(WorldCover.ArmorBonus, FixedArmorBonus));
            return new RangedCover(false, ArmorBonus, TakenCover.GetRaisedBonus(Fight, Target, FixedArmorBonus), StopsAmmunition, ThrownWeaponPenalty, ShotPenalty, WeaponShotPenalty);
        }

        // What hides the target's body from the eyes of the one that attacks from the origin, against the solids of the world, and the creatures on the way.
        // OriginCreature: null for what comes from a point, as a blast.
        private static RangedCover MeasureWorld(PlayerCharacter Target, Vector3 TargetPosition, Vector3 OriginPosition, MapInfo OriginFrame, PlayerCharacter OriginCreature)
        {
            MapInfo TargetFrame = CombatFrame.FrameOf(Target);
            RangedCoverRule Rule = RangedCoverRule.Active;
            if (OriginFrame == null || TargetFrame == null || Rule == null)
            {
                return new RangedCover();
            }

            Vector3 Origin = ChunkOrigin.ModelWorld(OriginPosition, ChunkOrigin.Shift(OriginFrame));
            Vector3 Eyes = Origin + Vector3.Up * (PhysicsManager.CharacterLength * .5f);
            if (OriginCreature != null)
            {
                Eyes = GetEyes(OriginCreature, Origin, OriginFrame);
            }

            Vector3 TargetFeet = ChunkOrigin.ModelWorld(TargetPosition, ChunkOrigin.Shift(TargetFrame));
            SightBody TargetBody = GetSeenBody(Target, TargetFeet, TargetFrame);
            List<MapInfo> ListChunk = GetChunksAlong(OriginFrame, TargetFrame, Origin, TargetFeet);
            int OpenPoints = 0;
            foreach (Vector3 BodyPoint in TargetBody.GetPoints(Eyes))
            {
                if (!IsObstructed(ListChunk, Eyes, BodyPoint))
                {
                    OpenPoints++;
                }
            }

            if (OpenPoints == 0)
            {
                return new RangedCover(true, 0);
            }

            int ObjectBonus = Rule.GetObjectArmorBonus(OpenPoints);
            Vector3 Rise = Vector3.Up * (PhysicsManager.CharacterLength * .5f);
            int CreatureBonus = GetCreatureCover(ListChunk, OriginCreature, Target, Origin + Rise, TargetFeet + Rise, Rule);
            return new RangedCover(false, Math.Max(ObjectBonus, CreatureBonus), ObjectBonus, false, 0);
        }

        // True when something solid of the world stands on the segment between the two points, in the frame of the chunk given, as a building. Like a measure of
        // cover, a field without ground or without a cover rule blocks nothing.
        internal static bool IsLineObstructed(MapInfo Frame, Vector3 From, Vector3 To)
        {
            if (Frame == null || RangedCoverRule.Active == null)
            {
                return false;
            }

            Vector3 Shift = ChunkOrigin.Shift(Frame);
            Vector3 Start = ChunkOrigin.ModelWorld(From, Shift);
            Vector3 End = ChunkOrigin.ModelWorld(To, Shift);
            return IsObstructed(GetChunksAlong(Frame, null, Start, End), Start, End);
        }

        // The chunks a line crosses, or passes near enough for a body of theirs to stand on it.
        private static List<MapInfo> GetChunksAlong(MapInfo From, MapInfo To, Vector3 Origin, Vector3 Center)
        {
            return ChunkCross.ChunksAlong(From, To, Origin, Center, PhysicsManager.CharacterRadius);
        }

        private static bool IsObstructed(List<MapInfo> ListChunk, Vector3 From, Vector3 To)
        {
            Vector3 Direction = To - From;
            float Length = Direction.Length();
            if (Length <= .1f)
            {
                return false;
            }
            Ray Path = new Ray(From, Direction / Length);
            float Reach = Length - .1f;
            return ChunkSolidQuery.TryRay(ListChunk, Path, Reach, int.MaxValue, out _) || ChunkSurfaceQuery.TryRay(ListChunk, Path, Reach, out _);
        }

        // The creatures that stand between the two and give the target no more than lesser cover. None without ground or without a cover rule.
        public static List<PlayerCharacter> GetCoveringCreatures(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            List<PlayerCharacter> ListCoveringCreature = new List<PlayerCharacter>();
            MapInfo OriginFrame = CombatFrame.FrameOf(Attacker);
            MapInfo TargetFrame = CombatFrame.FrameOf(Target);
            if (OriginFrame == null || TargetFrame == null || RangedCoverRule.Active == null)
            {
                return ListCoveringCreature;
            }

            Vector3 Rise = Vector3.Up * (PhysicsManager.CharacterLength * .5f);
            Vector3 Origin = ChunkOrigin.ModelWorld(Attacker.Position, ChunkOrigin.Shift(OriginFrame)) + Rise;
            Vector3 Center = ChunkOrigin.ModelWorld(Target.Position, ChunkOrigin.Shift(TargetFrame)) + Rise;
            List<MapInfo> ListChunk = GetChunksAlong(OriginFrame, TargetFrame, Origin, Center);
            foreach (KeyValuePair<PlayerCharacter, int> CreatureCover in GetCoverByCreature(ListChunk, Attacker, Target, Origin, Center, RangedCoverRule.Active))
            {
                if (CreatureCover.Value == LesserCoverBonus)
                {
                    ListCoveringCreature.Add(CreatureCover.Key);
                }
            }

            return ListCoveringCreature;
        }

        // The cover the creatures standing between the origin and the target give. The points are in the world model space.
        private static int GetCreatureCover(List<MapInfo> ListChunk, PlayerCharacter OriginCreature, PlayerCharacter Target, Vector3 Origin, Vector3 Center, RangedCoverRule Rule)
        {
            int Bonus = 0;
            foreach (int CreatureBonus in GetCoverByCreature(ListChunk, OriginCreature, Target, Origin, Center, Rule).Values)
            {
                Bonus = Math.Max(Bonus, CreatureBonus);
            }

            if (Target.Combat.ImprovesCreatureCover)
            {
                return Math.Min(StealthRules.GreaterCoverBonus, Bonus * 2);
            }

            return Bonus;
        }

        // The cover each creature on the line gives by itself, in each of the chunks the line crosses.
        private static Dictionary<PlayerCharacter, int> GetCoverByCreature(List<MapInfo> ListChunk, PlayerCharacter OriginCreature, PlayerCharacter Target, Vector3 Origin, Vector3 Center,
            RangedCoverRule Rule)
        {
            Dictionary<PlayerCharacter, int> DicBonusByCreature = new Dictionary<PlayerCharacter, int>();
            Vector3 Direction = Center - Origin;
            float Length = Direction.Length();
            if (Length <= .1f)
            {
                return DicBonusByCreature;
            }
            Ray Path = new Ray(Origin, Direction / Length);
            int LargestEndpoint = Convert.ToInt32(Target.CreatureSize.GetSize());
            if (OriginCreature != null)
            {
                LargestEndpoint = Math.Max(LargestEndpoint, Convert.ToInt32(OriginCreature.CreatureSize.GetSize()));
            }

            foreach (MapInfo Chunk in ListChunk)
            {
                Vector3 Shift = ChunkOrigin.Shift(Chunk);
                foreach (PlayerCharacter InterveningCreature in Chunk.People)
                {
                    if (InterveningCreature == OriginCreature || InterveningCreature == Target || InterveningCreature.Combat.Dead || InterveningCreature.Combat.Prone
                        || InterveningCreature.Combat.IsIncarnate)
                    {
                        continue;
                    }
                    Vector3 Feet = ChunkOrigin.ModelWorld(InterveningCreature.Position, Shift);
                    float? Entry = Path.Intersects(SightBody.CreateSeen(InterveningCreature, Feet).GetBox());
                    if (Entry.HasValue && Entry.Value > .1f && Entry.Value < Length - .1f)
                    {
                        int SizeDifference = Convert.ToInt32(InterveningCreature.CreatureSize.GetSize()) - LargestEndpoint;
                        DicBonusByCreature[InterveningCreature] = Rule.GetCreatureArmorBonus(SizeDifference);
                    }
                }
            }
            return DicBonusByCreature;
        }
    }
}
