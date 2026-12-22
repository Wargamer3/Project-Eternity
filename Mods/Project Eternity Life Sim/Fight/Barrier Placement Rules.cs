using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a spell's barrier can stand: the shape its form allows, laid flat only when its form can lie, no longer than its length, every point within the
    // spell's range of its user, near the spell user when its form says so, its middle in the spell user's sight, and in open space when its form needs it.
    public static class BarrierPlacementRules
    {
        // The heights a section is checked at against the solids of the world, as fractions of the height of a creature.
        private static readonly float[] ArrayCheckedHeight = new float[] { .2f, .8f };
        // A flat section only needs the room it lies in, just above its ends.
        private static readonly float[] ArrayFlatCheckedHeight = new float[] { .2f };
        // A barrier that shrinks to fit the open space is cut in pieces this long, each kept or left out.
        private const float FitPieceFeet = 1f;
        // A line laid flat is no narrower than this, as a bridge one creature crosses.
        private const int LeastLaidWidthFeet = 5;
        // How far from the middle of its user's space a bridge can start and still start beneath its feet.
        private const float BridgeStartFeet = 2.5f;

        /// <summary>
        /// Why the barrier can't stand where it is placed, for the combat log and the spell user. Empty when it can. A barrier that fits the open space is only
        /// checked for it once it is raised (FitToOpenSpace).
        /// </summary>
        public static string GetPlacementError(Skirmish Fight, PlayerCharacter SpellUser, SpellBarrierForm Form, BarrierPlacement Placement, int RangeFeet)
        {
            if (Placement == null)
            {
                return "it has no place.";
            }

            if (Placement.Shape == SpellBarrierForm.Shapes.Blocks && Form.Shape == SpellBarrierForm.Shapes.Blocks)
            {
                return GetBlocksError(Fight, SpellUser, Form, Placement, RangeFeet);
            }

            bool IsRound = SpellBarrierForm.IsAroundPoint(Placement.Shape);
            if (!AllowsShape(Form, Placement.Shape) || (IsRound && Placement.ListPoint.Count != 1) || (!IsRound && Placement.ListPoint.Count < 2))
            {
                return "it can't take that shape.";
            }

            bool IsBridge = Form.Shape == SpellBarrierForm.Shapes.Bridge;
            if (Placement.IsLaid && ((!Form.CanLieFlat && !IsBridge) || Placement.Shape != SpellBarrierForm.Shapes.Line || Placement.ListPoint.Count != 2))
            {
                return "it can't lie flat.";
            }

            if (!IsRound && Placement.GetLengthUnits() > PracticeMath.ToUnits(Form.MaxLengthFeet + .5f))
            {
                return "it is longer than " + Form.MaxLengthFeet + " feet.";
            }

            // The range counts from the spell user's space, as for a creature.
            float ReachUnits = PracticeMath.ToUnits(RangeFeet + .5f) + SpellUser.CreatureSize.GetSpaceRadiusUnits();
            if (IsRound)
            {
                ReachUnits -= PracticeMath.ToUnits(Form.RadiusFeet);
            }

            Vector3 SpellUserPosition = CombatFrame.PositionIn(SpellUser, Placement.Frame);
            if (IsBridge)
            {
                // A bridge starts beneath its user, so its length is its range.
                ReachUnits = Math.Max(ReachUnits, PracticeMath.ToUnits(Form.MaxLengthFeet + .5f) + SpellUser.CreatureSize.GetSpaceRadiusUnits());
                string BridgeError = GetBridgeError(SpellUser, SpellUserPosition, Form, Placement);
                if (BridgeError.Length > 0)
                {
                    return BridgeError;
                }
            }

            foreach (Vector3 Point in Placement.ListPoint)
            {
                Vector3 Offset = Point - SpellUserPosition;
                Offset.Z = 0f;
                if (Offset.Length() > ReachUnits)
                {
                    return "it reaches past " + RangeFeet + " feet.";
                }
            }

            List<BarrierSection> ListSection = new List<BarrierSection>();
            SpellBarrier.AddSections(ListSection, Form, Placement, 0);
            if (Form.PassesNearSpellUserFeet > 0 && !PassesNear(ListSection, SpellUser, SpellUserPosition, Form.PassesNearSpellUserFeet))
            {
                return "it must pass within " + Form.PassesNearSpellUserFeet + " feet of " + SpellUser.Name + ".";
            }

            if (!RangedCover.HasClearSight(SpellUser, CombatFrame.PointForCreature(SpellUser, Placement.GetMiddle(), Placement.Frame)))
            {
                return "its place is out of sight.";
            }

            string GroundError = GetGroundError(Form, Placement.Frame, ListSection);
            if (GroundError.Length > 0)
            {
                return GroundError;
            }

            if (!Form.NeedsOpenSpace || Form.FitsOpenSpace)
            {
                return string.Empty;
            }

            foreach (BarrierSection Section in ListSection)
            {
                string SectionError = GetOpenSpaceError(Fight, Placement.Frame, Section, GetIgnoredCreatures(Fight, Form));
                if (SectionError.Length > 0)
                {
                    return SectionError;
                }
            }

            return string.Empty;
        }

        // Why the bridge can't lie there: it lies flat from beneath its user's feet and rises or falls no steeper than it can.
        private static string GetBridgeError(PlayerCharacter SpellUser, Vector3 SpellUserPosition, SpellBarrierForm Form, BarrierPlacement Placement)
        {
            if (!Placement.IsLaid)
            {
                return "it can't take that shape.";
            }

            if (Vector3.Distance(Placement.ListPoint[0], SpellUserPosition) > PracticeMath.ToUnits(BridgeStartFeet))
            {
                return "it starts beneath the feet of " + SpellUser.Name + ".";
            }

            Vector3 Way = Placement.ListPoint[1] - Placement.ListPoint[0];
            float TiltDegrees = MathHelper.ToDegrees(MathF.Atan2(Math.Abs(Way.Z), new Vector2(Way.X, Way.Y).Length()));
            if (TiltDegrees > Form.MaxTiltDegrees + .5f)
            {
                return "it can't be steeper than " + Form.MaxTiltDegrees + " degrees.";
            }

            return string.Empty;
        }

        // Why the ground under the sections isn't the ground the barrier stands on, as stone for a trench. Checked at both ends and in the middle of each.
        private static string GetGroundError(SpellBarrierForm Form, MapInfo Frame, List<BarrierSection> ListSection)
        {
            if (Form.AllowedGround.Length == 0)
            {
                return string.Empty;
            }

            SpellZoneGround AllowedGround = new SpellZoneGround(Form.AllowedGround);
            foreach (BarrierSection Section in ListSection)
            {
                if (!AllowedGround.Covers(Section.Start, Frame) || !AllowedGround.Covers(Section.End, Frame) || !AllowedGround.Covers((Section.Start + Section.End) * .5f, Frame))
                {
                    return "it needs ground of " + Form.AllowedGround.Replace("|", " or ").ToLowerInvariant() + ".";
                }
            }

            return string.Empty;
        }

        // Creatures don't stand in the way of a bridge: it forms beneath the feet of those along it.
        private static List<PlayerCharacter> GetIgnoredCreatures(Skirmish Fight, SpellBarrierForm Form)
        {
            if (Form.Shape == SpellBarrierForm.Shapes.Bridge)
            {
                return Fight.Bodies;
            }

            return new List<PlayerCharacter>();
        }

        // Why the blocks can't stand there. Each needs range, sight and open space of its own.
        private static string GetBlocksError(Skirmish Fight, PlayerCharacter SpellUser, SpellBarrierForm Form, BarrierPlacement Placement, int RangeFeet)
        {
            if (Placement.ListPoint.Count == 0 || Placement.ListPoint.Count > Form.MaxBlocks)
            {
                return "it is up to " + Form.MaxBlocks + " blocks.";
            }

            float ReachUnits = PracticeMath.ToUnits(RangeFeet + .5f) + SpellUser.CreatureSize.GetSpaceRadiusUnits();
            Vector3 SpellUserPosition = CombatFrame.PositionIn(SpellUser, Placement.Frame);
            foreach (Vector3 BlockPoint in Placement.ListPoint)
            {
                if (Vector3.Distance(BlockPoint, SpellUserPosition) > ReachUnits)
                {
                    return "it reaches past " + RangeFeet + " feet.";
                }

                if (!RangedCover.HasClearSight(SpellUser, CombatFrame.PointForCreature(SpellUser, BlockPoint, Placement.Frame)))
                {
                    return "its place is out of sight.";
                }
            }

            List<BarrierSection> ListBlock = new List<BarrierSection>();
            SpellBarrier.AddSections(ListBlock, Form, Placement, 0);
            foreach (BarrierSection Block in ListBlock)
            {
                string BlockError = GetOpenSpaceError(Fight, Placement.Frame, Block, new List<PlayerCharacter>());
                if (BlockError.Length > 0)
                {
                    return BlockError;
                }

                foreach (BarrierSection OtherBlock in ListBlock)
                {
                    if (OtherBlock != Block && BlockBarrierRules.AreOverlapping(OtherBlock, Block))
                    {
                        return "two blocks can't share a place.";
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// The line laid flat as wide as it can be, up to its height, with both its long edges in open space, as a bridge narrowed to fit an alley. The placement as
        /// it is when even the narrowest width doesn't fit: its placement error tells why.
        /// </summary>
        public static BarrierPlacement FitLaidWidth(Skirmish Fight, SpellBarrierForm Form, BarrierPlacement Placement)
        {
            for (int WidthFeet = Math.Max(Form.HeightFeet, LeastLaidWidthFeet); WidthFeet >= LeastLaidWidthFeet; WidthFeet--)
            {
                BarrierPlacement Fitted = new BarrierPlacement(Placement.Frame, Placement.ListPoint, WidthFeet);
                List<BarrierSection> ListSection = new List<BarrierSection>();
                SpellBarrier.AddSections(ListSection, Form, Fitted, 0);
                bool IsOpen = true;
                foreach (BarrierSection Section in ListSection)
                {
                    IsOpen &= GetOpenSpaceError(Fight, Placement.Frame, Section, GetIgnoredCreatures(Fight, Form)).Length == 0;
                }

                if (IsOpen)
                {
                    return Fitted;
                }
            }

            return Placement;
        }

        /// <summary>
        /// The longest part of the line that stands in open space and still passes near enough the spell user, as a wall reduced to fit the smaller space.
        /// Null when no part of it does.
        /// </summary>
        public static BarrierPlacement FitToOpenSpace(Skirmish Fight, PlayerCharacter SpellUser, SpellBarrierForm Form, BarrierPlacement Placement)
        {
            Vector3 From = Placement.ListPoint[0];
            Vector3 To = Placement.ListPoint[Placement.ListPoint.Count - 1];
            int PieceCount = Math.Max(1, (int)Math.Ceiling(Placement.GetLengthUnits() / PracticeMath.ToUnits(FitPieceFeet)));
            Vector3 SpellUserPosition = CombatFrame.PositionIn(SpellUser, Placement.Frame);
            BarrierPlacement Longest = null;
            int LongestPieces = 0;
            int RunStart = 0;
            for (int P = 0; P <= PieceCount; P++)
            {
                bool IsOpen = P < PieceCount && IsOpenPiece(Fight, Form, Placement, From + (To - From) * ((float)P / PieceCount), From + (To - From) * ((float)(P + 1) / PieceCount));
                if (IsOpen)
                {
                    continue;
                }

                if (P - RunStart > LongestPieces)
                {
                    List<Vector3> ListRunPoint = new List<Vector3>();
                    ListRunPoint.Add(From + (To - From) * ((float)RunStart / PieceCount));
                    ListRunPoint.Add(From + (To - From) * ((float)P / PieceCount));
                    BarrierPlacement Run = new BarrierPlacement(Placement.Frame, SpellBarrierForm.Shapes.Line, ListRunPoint, Placement.IsLaid);
                    List<BarrierSection> ListRunSection = new List<BarrierSection>();
                    SpellBarrier.AddSections(ListRunSection, Form, Run, 0);
                    if (Form.PassesNearSpellUserFeet == 0 || PassesNear(ListRunSection, SpellUser, SpellUserPosition, Form.PassesNearSpellUserFeet))
                    {
                        Longest = Run;
                        LongestPieces = P - RunStart;
                    }
                }

                RunStart = P + 1;
            }

            return Longest;
        }

        // True when one piece of the line, as a section of its own, stands in open space.
        private static bool IsOpenPiece(Skirmish Fight, SpellBarrierForm Form, BarrierPlacement Placement, Vector3 PieceStart, Vector3 PieceEnd)
        {
            List<Vector3> ListPiecePoint = new List<Vector3>();
            ListPiecePoint.Add(PieceStart);
            ListPiecePoint.Add(PieceEnd);
            List<BarrierSection> ListPieceSection = new List<BarrierSection>();
            SpellBarrier.AddSections(ListPieceSection, Form, new BarrierPlacement(Placement.Frame, SpellBarrierForm.Shapes.Line, ListPiecePoint, Placement.IsLaid), 0);
            foreach (BarrierSection Section in ListPieceSection)
            {
                if (GetOpenSpaceError(Fight, Placement.Frame, Section, GetIgnoredCreatures(Fight, Form)).Length > 0)
                {
                    return false;
                }
            }

            return true;
        }

        // Why the section doesn't stand in open space: a creature in its way, or something solid of the world along its middle, and along its edges for a flat one.
        // Empty when it does.
        // ListIgnoredCreature: the creatures that move with the section, as those standing on a block that moves, or that it forms beneath.
        public static string GetOpenSpaceError(Skirmish Fight, MapInfo Frame, BarrierSection Section, List<PlayerCharacter> ListIgnoredCreature)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.Combat.Dead || ListIgnoredCreature.Contains(Combatant))
                {
                    continue;
                }

                if (Section.GetGroundDistance(CombatFrame.PositionIn(Combatant, Frame)) < Combatant.CreatureSize.GetSpaceRadiusUnits())
                {
                    return "it would pass through " + Combatant.Name + ".";
                }
            }

            float[] ArrayHeight = ArrayCheckedHeight;
            if (Section.Orientation == BarrierSection.Orientations.Flat)
            {
                ArrayHeight = ArrayFlatCheckedHeight;
            }

            // A flat section also needs room along both its long edges.
            List<Vector3> ListOffset = new List<Vector3>();
            ListOffset.Add(Vector3.Zero);
            if (Section.Orientation == BarrierSection.Orientations.Flat)
            {
                Vector3 Along = Section.End - Section.Start;
                Along.Z = 0f;
                Vector3 Across = Vector3.Normalize(new Vector3(-Along.Y, Along.X, 0f)) * (Section.SpanUnits * .5f);
                ListOffset.Add(Across);
                ListOffset.Add(-Across);
            }

            foreach (float CheckedHeight in ArrayHeight)
            {
                Vector3 Rise = new Vector3(0f, 0f, PhysicsManager.CharacterLength * CheckedHeight);
                foreach (Vector3 Offset in ListOffset)
                {
                    if (RangedCover.IsLineObstructed(Frame, Section.Start + Rise + Offset, Section.End + Rise + Offset))
                    {
                        return "it would pass through something solid.";
                    }
                }
            }

            return string.Empty;
        }

        // True when a section comes within the distance of the space of the spell user.
        private static bool PassesNear(List<BarrierSection> ListSection, PlayerCharacter SpellUser, Vector3 SpellUserPosition, int DistanceFeet)
        {
            float NearUnits = PracticeMath.ToUnits(DistanceFeet + .5f) + SpellUser.CreatureSize.GetSpaceRadiusUnits();
            foreach (BarrierSection Section in ListSection)
            {
                if (Section.GetGroundDistance(SpellUserPosition) <= NearUnits)
                {
                    return true;
                }
            }

            return false;
        }

        // A path can be raised as a single line, a bridge is one, and a barrier can be raised in its alternate shape, as a wall of fire raised as a ring.
        private static bool AllowsShape(SpellBarrierForm Form, SpellBarrierForm.Shapes Shape)
        {
            if (Shape == Form.Shape)
            {
                return true;
            }

            if (Shape == SpellBarrierForm.Shapes.Line && (Form.Shape == SpellBarrierForm.Shapes.Path || Form.Shape == SpellBarrierForm.Shapes.Bridge))
            {
                return true;
            }

            return Shape != SpellBarrierForm.Shapes.None && Shape == Form.AlternateShape;
        }
    }
}
