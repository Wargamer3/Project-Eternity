using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class RangedCoverRule
    {
        public static RangedCoverRule Active;

        public abstract int GetObjectArmorBonus(int OpenEdges);
        public abstract int GetCreatureArmorBonus(int SizeDifference);
    }

    internal readonly struct RangedCover
    {
        internal readonly bool Blocked;
        internal readonly int ArmorBonus;
        // A barrier on the line stops the ammunition of physical ranged attacks, and gives a thrown weapon this circumstance penalty, as a wall of wind.
        internal readonly bool StopsAmmunition;
        internal readonly int ThrownWeaponPenalty;

        internal RangedCover(bool Blocked, int ArmorBonus)
            : this(Blocked, ArmorBonus, false, 0)
        {
        }

        internal RangedCover(bool Blocked, int ArmorBonus, bool StopsAmmunition, int ThrownWeaponPenalty)
        {
            this.Blocked = Blocked;
            this.ArmorBonus = ArmorBonus;
            this.StopsAmmunition = StopsAmmunition;
            this.ThrownWeaponPenalty = ThrownWeaponPenalty;
        }

        // True when nothing solid stands between the eyes of the viewer and the point, such as a space a spell user sees and teleports to, and no barrier of its
        // fight it can't see through, as a wall of ice; or when the viewer sees the point through the eyes of a barrier it raised, as a wall of flesh. Like a measure
        // of cover, a field without ground or without a cover rule blocks nothing. The point is in the frame of the viewer's chunk. A point in a neighboring chunk is
        // checked against that chunk's solids too.
        internal static bool HasClearSight(PlayerCharacter Viewer, Vector3 Point)
        {
            return HasDirectSight(Viewer, Point) || SeesThroughBarrierEyes(Viewer, Point);
        }

        private static bool HasDirectSight(PlayerCharacter Viewer, Vector3 Point)
        {
            MapInfo Area = Viewer.SharedMapContex.CurrentMapInfo;
            if (Area == null || RangedCoverRule.Active == null)
            {
                return true;
            }

            if (Viewer.Combat.CombatEncounter != null)
            {
                CreatureVision.Visions Vision = CreatureVision.GetVision(Viewer);
                foreach (SpellBarrier StandingBarrier in Viewer.Combat.CombatEncounter.Fight.GetSpellBarriers())
                {
                    Vector3 From = StandingBarrier.ToBarrierFrame(Viewer.Position, Area) + SpellBarrier.LineRise;
                    Vector3 To = StandingBarrier.ToBarrierFrame(Point, Area) + SpellBarrier.LineRise;
                    if (StandingBarrier.GetSightAcross(Vision, From, To) == SpellBarrierForm.Sights.Opaque)
                    {
                        return false;
                    }
                }
            }

            Vector3 Shift = ChunkOrigin.Shift(Area);
            float CenterHeight = PhysicsManager.CharacterLength * .5f;
            Vector3 Origin = ChunkOrigin.ModelWorld(Viewer.Position, Shift) + Vector3.Up * CenterHeight;
            Vector3 Center = ChunkOrigin.ModelWorld(Point, Shift) + Vector3.Up * CenterHeight;
            return !IsObstructed(GetChunksAlong(Area, ChunkCross.At(Center.X, Center.Z)), Origin, Center);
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

        // The origin is a point in the frame of the chunk given, as where a thrown weapon struck before. The attacker and the target may stand in different chunks:
        // the line between them is checked against the solids and the creatures of both, then against the barriers of the attacker's fight, which can stop the line,
        // as a wall of force, or give cover across them, as a wall of thorns. The ignored barrier, as a bulwark whose limbs attack, counts for nothing; null for none.
        internal static RangedCover Measure(PlayerCharacter Attacker, PlayerCharacter Target, Vector3 OriginPosition, MapInfo OriginFrame, PlayerCharacter OriginCreature,
            SpellBarrier IgnoredBarrier)
        {
            RangedCover WorldCover = MeasureWorld(Target, OriginPosition, OriginFrame, OriginCreature);
            if (WorldCover.Blocked || Attacker.Combat.CombatEncounter == null)
            {
                return WorldCover;
            }

            MapInfo TargetFrame = CombatFrame.FrameOf(Target);
            int ArmorBonus = WorldCover.ArmorBonus;
            bool StopsAmmunition = false;
            int ThrownWeaponPenalty = 0;
            foreach (SpellBarrier StandingBarrier in Attacker.Combat.CombatEncounter.Fight.GetSpellBarriers())
            {
                if (StandingBarrier.Shelters(Target))
                {
                    ArmorBonus = Math.Max(ArmorBonus, StandingBarrier.Form.ShelterCoverBonus);
                }

                Vector3 From = StandingBarrier.ToBarrierFrame(OriginPosition, OriginFrame) + SpellBarrier.LineRise;
                Vector3 To = StandingBarrier.ToBarrierFrame(Target.Position, TargetFrame) + SpellBarrier.LineRise;
                if (StandingBarrier == IgnoredBarrier || StandingBarrier.GetCrossedSection(From, To) == null)
                {
                    continue;
                }

                if (StandingBarrier.Form.BlocksEffect)
                {
                    return new RangedCover(true, 0);
                }

                ArmorBonus = Math.Max(ArmorBonus, StandingBarrier.Form.CoverBonus);
                StopsAmmunition |= StandingBarrier.Form.StopsAmmunition;
                ThrownWeaponPenalty = Math.Max(ThrownWeaponPenalty, StandingBarrier.Form.ThrownWeaponPenalty);
            }

            foreach (SpellZone ActiveZone in Attacker.Combat.CombatEncounter.Fight.GetSpellZones())
            {
                // One that stands in a trench has cover from those outside it, and they from it.
                if (ActiveZone.Edge != null && ActiveZone.ContainsPoint(OriginPosition, OriginFrame) != ActiveZone.ContainsPoint(Target.Position, TargetFrame))
                {
                    ArmorBonus = Math.Max(ArmorBonus, ActiveZone.Edge.CoverBonus);
                }
            }

            return new RangedCover(false, ArmorBonus, StopsAmmunition, ThrownWeaponPenalty);
        }

        // The line between the origin and the target against the solids and the creatures of the world.
        private static RangedCover MeasureWorld(PlayerCharacter Target, Vector3 OriginPosition, MapInfo OriginFrame, PlayerCharacter OriginCreature)
        {
            MapInfo TargetFrame = CombatFrame.FrameOf(Target);
            RangedCoverRule Rule = RangedCoverRule.Active;
            if (OriginFrame == null || TargetFrame == null || Rule == null)
            {
                return new RangedCover();
            }

            float CenterHeight = PhysicsManager.CharacterLength * .5f;
            Vector3 Origin = ChunkOrigin.ModelWorld(OriginPosition, ChunkOrigin.Shift(OriginFrame)) + Vector3.Up * CenterHeight;
            Vector3 Center = ChunkOrigin.ModelWorld(Target.Position, ChunkOrigin.Shift(TargetFrame)) + Vector3.Up * CenterHeight;
            MapInfo[] ArrayChunk = GetChunksAlong(OriginFrame, TargetFrame);
            if (!IsObstructed(ArrayChunk, Origin, Center))
            {
                return new RangedCover(false, GetCreatureCover(ArrayChunk, OriginCreature, Target, Origin, Center, Rule));
            }

            Vector3 Side = Vector3.Cross(Vector3.Up, Center - Origin);
            if (Side.LengthSquared() < .001f)
            {
                Side = Vector3.UnitX;
            }
            Side = Vector3.Normalize(Side) * (PhysicsManager.CharacterRadius * .85f);
            Vector3 Height = Vector3.Up * (CenterHeight * .8f);
            Vector3[] ArrayEdge = new Vector3[] { Center + Side, Center - Side, Center + Height, Center - Height };
            int OpenEdges = 0;
            foreach (Vector3 TargetEdge in ArrayEdge)
            {
                if (!IsObstructed(ArrayChunk, Origin, TargetEdge))
                {
                    OpenEdges++;
                }
            }
            if (OpenEdges == 0)
            {
                return new RangedCover(true, 0);
            }
            return new RangedCover(false, Rule.GetObjectArmorBonus(OpenEdges));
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
            return IsObstructed(new MapInfo[] { Frame }, ChunkOrigin.ModelWorld(From, Shift), ChunkOrigin.ModelWorld(To, Shift));
        }

        // The chunks a line between two chunks crosses: both of them, or the one when they are the same.
        private static MapInfo[] GetChunksAlong(MapInfo From, MapInfo To)
        {
            if (To == null || To == From)
            {
                return new MapInfo[] { From };
            }

            return new MapInfo[] { From, To };
        }

        private static bool IsObstructed(MapInfo[] ArrayChunk, Vector3 From, Vector3 To)
        {
            Vector3 Direction = To - From;
            float Length = Direction.Length();
            if (Length <= .1f)
            {
                return false;
            }
            Ray Path = new Ray(From, Direction / Length);
            float Reach = Length - .1f;
            return ChunkSolidQuery.TryRay(ArrayChunk, Path, Reach, int.MaxValue, out _) || ChunkSurfaceQuery.TryRay(ArrayChunk, Path, Reach, out _);
        }

        // The cover the creatures standing between the origin and the target give, in each of the chunks the line crosses. The points are in the world model space.
        private static int GetCreatureCover(MapInfo[] ArrayChunk, PlayerCharacter OriginCreature, PlayerCharacter Target, Vector3 Origin, Vector3 Center, RangedCoverRule Rule)
        {
            Vector3 Direction = Center - Origin;
            float Length = Direction.Length();
            if (Length <= .1f)
            {
                return 0;
            }
            Ray Path = new Ray(Origin, Direction / Length);
            Vector3 LowerCorner = new Vector3(-PhysicsManager.CharacterRadius, 0f, -PhysicsManager.CharacterRadius);
            Vector3 UpperCorner = new Vector3(PhysicsManager.CharacterRadius, PhysicsManager.CharacterLength, PhysicsManager.CharacterRadius);
            int LargestEndpoint = Math.Max(Convert.ToInt32(OriginCreature.CreatureSize.GetSize()), Convert.ToInt32(Target.CreatureSize.GetSize()));
            int Bonus = 0;
            foreach (MapInfo Chunk in ArrayChunk)
            {
                Vector3 Shift = ChunkOrigin.Shift(Chunk);
                foreach (PlayerCharacter InterveningCreature in Chunk.People)
                {
                    if (InterveningCreature == OriginCreature || InterveningCreature == Target || InterveningCreature.Combat.Dead || InterveningCreature.Combat.Prone)
                    {
                        continue;
                    }
                    Vector3 Feet = ChunkOrigin.ModelWorld(InterveningCreature.Position, Shift);
                    float? Entry = Path.Intersects(new BoundingBox(Feet + LowerCorner, Feet + UpperCorner));
                    if (Entry.HasValue && Entry.Value > .1f && Entry.Value < Length - .1f)
                    {
                        int SizeDifference = Convert.ToInt32(InterveningCreature.CreatureSize.GetSize()) - LargestEndpoint;
                        Bonus = Math.Max(Bonus, Rule.GetCreatureArmorBonus(SizeDifference));
                    }
                }
            }
            return Bonus;
        }
    }
}
