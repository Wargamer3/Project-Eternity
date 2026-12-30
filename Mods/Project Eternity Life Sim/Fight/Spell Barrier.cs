using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A barrier a spell raised on the field while it lasts, as a wall of stone or a ring of fire: straight sections along the path the spell user placed it on,
    /// in the frame of one chunk, or a line laid flat as a bridge or stairs. What it stops comes from its form: creatures, effects, sight; it gives cover across it.
    /// </summary>
    public sealed class SpellBarrier
    {
        // The thinnest a section stands in the physics: a wall an inch thick still stops a creature.
        private const float LeastPhysicalThicknessUnits = 2f;
        // The fewest sections a ring is drawn with.
        private const int LeastRingSections = 6;
        // A dome rises in rings this high, each narrower than the one below it, and closes on top with strips this wide.
        private const float DomeLevelFeet = 5f;
        // A creature this close to a section, past the space it takes, is adjacent to it: creatures don't stand on a grid.
        private const float AdjacentGapFeet = 2.5f;
        // A line between two creatures runs from the middle of one body to the middle of the other, this high above their feet.
        public static readonly Vector3 LineRise = new Vector3(0f, 0f, PhysicsManager.CharacterLength * .5f);

        public readonly ActiveSpell SourceSpell;
        public readonly SpellBarrierForm Form;
        public readonly MapInfo Frame;
        public readonly List<BarrierSection> ListSection;
        // How many more starts of its user's turn the barrier stands for, as a wall of briars that lasts for a round. 0 for as long as its spell.
        public int RoundsLeft;
        // How many times a section moved, for the physics to follow it.
        public int MoveCount;
        // The AC of each section: the spell DC, or the form's own.
        public readonly int ArmorClass;
        // The creature a cage holds. Null for a barrier placed by the spell user.
        public readonly PlayerCharacter CagedCreature;
        // The barrier lies flat between its two ends, as a bridge: creatures walk along it.
        public readonly bool IsLaid;
        // The save each flyer made to fly through the barrier and the round it made it in: it holds for the rest of that turn (BarrierFlightCrossing).
        private readonly Dictionary<PlayerCharacter, int> DicFlightSaveRoundByFlyer;
        private readonly Dictionary<PlayerCharacter, StrikeDegree> DicFlightSaveDegreeByFlyer;

        public SpellBarrier(ActiveSpell SourceSpell, SpellBarrierForm Form, BarrierPlacement Placement, int HeightenSteps)
        {
            this.SourceSpell = SourceSpell;
            this.Form = Form;
            Frame = Placement.Frame;
            IsLaid = Placement.IsLaid;
            ListSection = new List<BarrierSection>();
            DicFlightSaveRoundByFlyer = new Dictionary<PlayerCharacter, int>();
            DicFlightSaveDegreeByFlyer = new Dictionary<PlayerCharacter, StrikeDegree>();
            ArmorClass = Form.ArmorClass;
            if (Form.ArmorClassIsSpellDC)
            {
                ArmorClass = SourceSpell.DifficultyClass;
            }

            int SectionHitPoints = 0;
            if (Form.HasHitPoints)
            {
                SectionHitPoints = Form.HitPoints + Form.HitPointsPerHeighten * HeightenSteps;
            }

            AddSections(ListSection, Form, Placement, SectionHitPoints);
        }

        // A cage around the creature, with the Hit Points of each side: a square just around its space, as high as the form says or a little higher than the creature.
        public SpellBarrier(ActiveSpell SourceSpell, SpellBarrierForm Form, PlayerCharacter CagedCreature, int SectionHitPoints)
        {
            this.SourceSpell = SourceSpell;
            this.Form = Form;
            this.CagedCreature = CagedCreature;
            Frame = CombatFrame.FrameOf(CagedCreature);
            ListSection = new List<BarrierSection>();
            DicFlightSaveRoundByFlyer = new Dictionary<PlayerCharacter, int>();
            DicFlightSaveDegreeByFlyer = new Dictionary<PlayerCharacter, StrikeDegree>();
            ArmorClass = Form.ArmorClass;
            if (Form.ArmorClassIsSpellDC)
            {
                ArmorClass = SourceSpell.DifficultyClass;
            }

            float ThicknessUnits = Math.Max(PracticeMath.ToUnits(Form.ThicknessFeet), LeastPhysicalThicknessUnits);
            float HalfSideUnits = CagedCreature.CreatureSize.GetSpaceRadiusUnits() + ThicknessUnits * .5f + PracticeMath.ToUnits(.5f);
            float HeightUnits = PracticeMath.ToUnits(Form.HeightFeet);
            if (HeightUnits <= 0f)
            {
                HeightUnits = PhysicsManager.CharacterLength + PracticeMath.ToUnits(1f);
            }

            // What clings to the creature, as a vine, is one section across its space.
            if (Form.Shape == SpellBarrierForm.Shapes.Clinging)
            {
                Vector3 Across = new Vector3(CagedCreature.CreatureSize.GetSpaceRadiusUnits(), 0f, 0f);
                AddLineSections(ListSection, CagedCreature.Position - Across, CagedCreature.Position + Across, BarrierSection.Orientations.Upright, HalfSideUnits * 4f, ThicknessUnits,
                    HeightUnits, SectionHitPoints);
                return;
            }

            AddSquareSections(ListSection, CagedCreature.Position, HalfSideUnits, HalfSideUnits * 2f, ThicknessUnits, HeightUnits, Form.IsRoofed, SectionHitPoints);
        }

        /// <summary>
        /// Adds the sections of a barrier of the form placed as given to the list: a line or a path cut into sections, upright or laid flat, a ring of sections
        /// around a center, a square, or a dome of rings, each narrower than the one below it, closed on top.
        /// </summary>
        public static void AddSections(List<BarrierSection> ListSection, SpellBarrierForm Form, BarrierPlacement Placement, int SectionHitPoints)
        {
            float ThicknessUnits = Math.Max(PracticeMath.ToUnits(Form.ThicknessFeet), LeastPhysicalThicknessUnits);
            float SectionUnits = PracticeMath.ToUnits(Math.Max(1, Form.SectionLengthFeet));
            float HeightUnits = PracticeMath.ToUnits(Form.HeightFeet);
            float RadiusUnits = PracticeMath.ToUnits(Form.RadiusFeet);
            if (Placement.Shape == SpellBarrierForm.Shapes.Square)
            {
                AddSquareSections(ListSection, Placement.ListPoint[0], RadiusUnits, SectionUnits, ThicknessUnits, HeightUnits, Form.IsRoofed, SectionHitPoints);
                return;
            }

            if (Placement.Shape == SpellBarrierForm.Shapes.Ring)
            {
                AddRingSections(ListSection, Placement.ListPoint[0], RadiusUnits, SectionUnits, ThicknessUnits, HeightUnits, SectionHitPoints);
                return;
            }

            if (Placement.Shape == SpellBarrierForm.Shapes.Hemisphere)
            {
                AddDomeSections(ListSection, Placement.ListPoint[0], RadiusUnits, SectionUnits, ThicknessUnits, SectionHitPoints);
                return;
            }

            // A pillar fills the circle around its center as a square of the same area, one section from the ground to its height.
            if (Placement.Shape == SpellBarrierForm.Shapes.Pillar)
            {
                float HalfSideUnits = RadiusUnits * (float)Math.Sqrt(Math.PI) * .5f;
                Vector3 Top = Placement.ListPoint[0] + new Vector3(0f, 0f, HeightUnits);
                AddLineSections(ListSection, Top - new Vector3(HalfSideUnits, 0f, 0f), Top + new Vector3(HalfSideUnits, 0f, 0f), BarrierSection.Orientations.Flat, HalfSideUnits * 4f,
                    HeightUnits, HalfSideUnits * 2f, SectionHitPoints);
                return;
            }

            // Blocks stand apart, each a cube whose foot is centered on its point.
            if (Placement.Shape == SpellBarrierForm.Shapes.Blocks)
            {
                foreach (Vector3 BlockPoint in Placement.ListPoint)
                {
                    Vector3 BlockTop = BlockPoint + new Vector3(0f, 0f, HeightUnits);
                    Vector3 HalfSide = new Vector3(SectionUnits * .5f, 0f, 0f);
                    AddLineSections(ListSection, BlockTop - HalfSide, BlockTop + HalfSide, BarrierSection.Orientations.Flat, SectionUnits, HeightUnits, SectionUnits, SectionHitPoints);
                }

                return;
            }

            BarrierSection.Orientations Orientation = BarrierSection.Orientations.Upright;
            float SpanUnits = HeightUnits;
            if (Placement.IsLaid)
            {
                Orientation = BarrierSection.Orientations.Flat;
                if (Placement.LaidWidthFeet > 0)
                {
                    SpanUnits = PracticeMath.ToUnits(Placement.LaidWidthFeet);
                }
            }

            for (int P = 1; P < Placement.ListPoint.Count; P++)
            {
                AddLineSections(ListSection, Placement.ListPoint[P - 1], Placement.ListPoint[P], Orientation, SectionUnits, ThicknessUnits, SpanUnits, SectionHitPoints);
            }
        }

        // What clings to a creature, as a chain or a vine, goes where it goes.
        public void FollowClungCreature()
        {
            if (Form.Shape != SpellBarrierForm.Shapes.Clinging || CagedCreature == null || ListSection.Count == 0)
            {
                return;
            }

            Vector3 Across = new Vector3(CagedCreature.CreatureSize.GetSpaceRadiusUnits(), 0f, 0f);
            Vector3 Offset = ToBarrierFrame(CagedCreature.Position, CombatFrame.FrameOf(CagedCreature)) - Across - ListSection[0].Start;
            if (Offset.LengthSquared() > 1f)
            {
                ReplaceSection(ListSection[0], ListSection[0].CreateMoved(Offset));
            }
        }

        // A section that moved takes the place of the one it was.
        public void ReplaceSection(BarrierSection OldSection, BarrierSection NewSection)
        {
            ListSection[ListSection.IndexOf(OldSection)] = NewSection;
            MoveCount++;
        }

        // Cuts a straight piece of the barrier into sections of the same length, none longer than the section length: along the ground for an upright piece,
        // from end to end for a flat one, whose span is its width.
        private static void AddLineSections(List<BarrierSection> ListSection, Vector3 From, Vector3 To, BarrierSection.Orientations Orientation, float SectionUnits,
            float ThicknessUnits, float SpanUnits, int SectionHitPoints)
        {
            Vector3 Step = To - From;
            float Length = new Vector2(Step.X, Step.Y).Length();
            if (Orientation == BarrierSection.Orientations.Flat)
            {
                Length = Step.Length();
            }

            int SectionCount = Math.Max(1, (int)Math.Ceiling(Length / SectionUnits - .001f));
            for (int S = 0; S < SectionCount; S++)
            {
                Vector3 SectionStart = From + Step * ((float)S / SectionCount);
                Vector3 SectionEnd = From + Step * ((float)(S + 1) / SectionCount);
                ListSection.Add(new BarrierSection(SectionStart, SectionEnd, Orientation, ThicknessUnits, SpanUnits, SectionHitPoints));
            }
        }

        // The four sides of a square around its center, each cut into sections, and a roof over them when it closes on top, as a hollow cube.
        private static void AddSquareSections(List<BarrierSection> ListSection, Vector3 Center, float HalfSideUnits, float SectionUnits, float ThicknessUnits, float HeightUnits,
            bool IsRoofed, int SectionHitPoints)
        {
            Vector3[] ArrayCorner = new Vector3[]
            {
                Center + new Vector3(-HalfSideUnits, -HalfSideUnits, 0f), Center + new Vector3(HalfSideUnits, -HalfSideUnits, 0f),
                Center + new Vector3(HalfSideUnits, HalfSideUnits, 0f), Center + new Vector3(-HalfSideUnits, HalfSideUnits, 0f),
            };
            for (int C = 0; C < ArrayCorner.Length; C++)
            {
                AddLineSections(ListSection, ArrayCorner[C], ArrayCorner[(C + 1) % ArrayCorner.Length], BarrierSection.Orientations.Upright, SectionUnits, ThicknessUnits,
                    HeightUnits, SectionHitPoints);
            }

            if (IsRoofed)
            {
                float Overhang = HalfSideUnits + ThicknessUnits * .5f;
                Vector3 RoofStart = Center + new Vector3(-Overhang, 0f, HeightUnits);
                Vector3 RoofEnd = Center + new Vector3(Overhang, 0f, HeightUnits);
                AddLineSections(ListSection, RoofStart, RoofEnd, BarrierSection.Orientations.Flat, SectionUnits, ThicknessUnits, Overhang * 2f, SectionHitPoints);
            }
        }

        // A ring is drawn as straight sections between points around its center, as many as its length holds sections.
        private static void AddRingSections(List<BarrierSection> ListSection, Vector3 Center, float RadiusUnits, float SectionUnits, float ThicknessUnits, float HeightUnits,
            int SectionHitPoints)
        {
            int SectionCount = Math.Max(LeastRingSections, (int)Math.Ceiling(MathHelper.TwoPi * RadiusUnits / SectionUnits - .001f));
            for (int S = 0; S < SectionCount; S++)
            {
                float StartAngle = MathHelper.TwoPi * S / SectionCount;
                float EndAngle = MathHelper.TwoPi * (S + 1) / SectionCount;
                Vector3 SectionStart = Center + new Vector3((float)Math.Cos(StartAngle), (float)Math.Sin(StartAngle), 0f) * RadiusUnits;
                Vector3 SectionEnd = Center + new Vector3((float)Math.Cos(EndAngle), (float)Math.Sin(EndAngle), 0f) * RadiusUnits;
                ListSection.Add(new BarrierSection(SectionStart, SectionEnd, BarrierSection.Orientations.Upright, ThicknessUnits, HeightUnits, SectionHitPoints));
            }
        }

        // A dome over the center: rings one level high, each as wide as the sphere at its foot, and flat strips across the top of the last one, each as long as
        // the circle where it lies nearest the center.
        private static void AddDomeSections(List<BarrierSection> ListSection, Vector3 Center, float RadiusUnits, float SectionUnits, float ThicknessUnits, int SectionHitPoints)
        {
            float LevelUnits = PracticeMath.ToUnits(DomeLevelFeet);
            int LevelCount = Math.Max(1, (int)Math.Ceiling(RadiusUnits / LevelUnits - .001f));
            float TopRadiusUnits = RadiusUnits;
            for (int L = 0; L < LevelCount; L++)
            {
                float Bottom = L * LevelUnits;
                float Top = Math.Min(RadiusUnits, Bottom + LevelUnits);
                TopRadiusUnits = (float)Math.Sqrt(Math.Max(0f, RadiusUnits * RadiusUnits - Bottom * Bottom));
                AddRingSections(ListSection, Center + new Vector3(0f, 0f, Bottom), TopRadiusUnits, SectionUnits, ThicknessUnits, Top - Bottom, SectionHitPoints);
            }

            float Edge = TopRadiusUnits + ThicknessUnits * .5f;
            int StripCount = Math.Max(1, (int)Math.Ceiling(Edge * 2f / LevelUnits - .001f));
            float StripWidth = Edge * 2f / StripCount;
            for (int S = 0; S < StripCount; S++)
            {
                float Near = -Edge + StripWidth * S;
                float Far = Near + StripWidth;
                float NearestToCenter = 0f;
                if (Near > 0f || Far < 0f)
                {
                    NearestToCenter = Math.Min(Math.Abs(Near), Math.Abs(Far));
                }

                float HalfLength = (float)Math.Sqrt(Math.Max(0f, Edge * Edge - NearestToCenter * NearestToCenter));
                float Across = (Near + Far) * .5f;
                Vector3 StripStart = Center + new Vector3(-HalfLength, Across, RadiusUnits);
                Vector3 StripEnd = Center + new Vector3(HalfLength, Across, RadiusUnits);
                AddLineSections(ListSection, StripStart, StripEnd, BarrierSection.Orientations.Flat, SectionUnits, ThicknessUnits, StripWidth, SectionHitPoints);
            }
        }

        /// <summary>
        /// The section takes the damage, by type: none of a type it is immune to, more of the type it is weak to, then less its Hardness once. A section brought to
        /// 0 Hit Points is destroyed, and leaves what the form says unless the damage includes the type that leaves nothing; the spell ends with it when the form
        /// says so, as a broken cage. Returns the damage it took.
        /// </summary>
        public int DamageSection(BarrierSection Section, Dictionary<string, int> DicDamageByType)
        {
            return DamageSection(Section, DicDamageByType, 0, 0);
        }

        // IgnoredHardness: the damage ignores the section's Hardness when it is no more than this. LoweredHardness: it ignores that much of any Hardness. 0 for none.
        public int DamageSection(BarrierSection Section, Dictionary<string, int> DicDamageByType, int IgnoredHardness, int LoweredHardness)
        {
            bool LeavesNothing;
            int Damage = GetDamageTaken(Section, DicDamageByType, IgnoredHardness, LoweredHardness, out LeavesNothing);
            Section.HitPoints = Math.Max(0, Section.HitPoints - Damage);
            if (Section.HitPoints == 0 && Damage > 0)
            {
                Section.IsDestroyed = true;
                Section.LeavesLeftover = Form.DestroyedLeftover != SpellBarrierForm.Leftovers.Nothing && !LeavesNothing;
                if (Form.EndsWhenSectionFalls)
                {
                    SourceSpell.SpellUser.ActiveSpells.EndSpell(SourceSpell);
                }
            }

            return Damage;
        }

        /// <summary>
        /// The damage a section takes from the damage by type: none of a type it is immune to, more of the type it is weak to, then less its Hardness once.
        /// LeavesNothing tells whether the damage includes the type that leaves nothing of a destroyed section, as fire on ice.
        /// </summary>
        public int GetDamageTaken(BarrierSection Section, Dictionary<string, int> DicDamageByType, int IgnoredHardness, int LoweredHardness, out bool LeavesNothing)
        {
            int Damage = 0;
            LeavesNothing = false;
            foreach (KeyValuePair<string, int> TypeDamage in DicDamageByType)
            {
                if (TypeDamage.Value <= 0 || BattleCondition.Listed(Form.ImmuneDamageTypes.Replace('|', ','), TypeDamage.Key))
                {
                    continue;
                }

                Damage += TypeDamage.Value;
                if (Form.WeaknessType.Length > 0 && string.Equals(Form.WeaknessType, TypeDamage.Key, StringComparison.OrdinalIgnoreCase))
                {
                    Damage += Form.WeaknessAmount;
                }

                if (Form.NoLeftoverDamageType.Length > 0 && string.Equals(Form.NoLeftoverDamageType, TypeDamage.Key, StringComparison.OrdinalIgnoreCase))
                {
                    LeavesNothing = true;
                }
            }

            int Hardness = GetHardness(Section);
            if (Hardness <= IgnoredHardness)
            {
                return Damage;
            }

            return Math.Max(0, Damage - Math.Max(0, Hardness - LoweredHardness));
        }

        // The Hardness of the section, less what a spell that weakens it took.
        public int GetHardness(BarrierSection Section)
        {
            return Math.Max(0, Form.Hardness - Section.HardnessReduction);
        }

        // Tells the combat log what the section took and what is left of it.
        public void ReportSectionDamage(Skirmish Fight, BarrierSection Section, int Damage)
        {
            CombatLogLine DamageLine = new CombatLogLine().AddText("The section takes ").AddNumber(Damage).AddText(" damage");
            if (Section.IsDestroyed)
            {
                DamageLine.AddText(" and falls.");
            }
            else
            {
                DamageLine.AddText(", ").AddNumber(Section.HitPoints).AddText(" HP left.");
            }

            Fight.ReportOutcome(DamageLine);
            if (Section.IsDestroyed)
            {
                ApplySectionFallMoment(Fight, Section);
            }
        }

        // The spell acts on the creatures in the space of a section that falls or adjacent to it, as steel that shatters.
        private void ApplySectionFallMoment(Skirmish Fight, BarrierSection FallenSection)
        {
            // What clings to a creature only concerns that one.
            if (Form.Shape == SpellBarrierForm.Shapes.Clinging && CagedCreature != null)
            {
                if (CagedCreature.CurrentHP > 0)
                {
                    SourceSpell.SourceCastableSpell.ApplyMoment(Fight, SourceSpell, CagedCreature, LifeSimRequirement.BarrierSectionDestroyedRequirementName, false);
                }

                return;
            }

            foreach (PlayerCharacter Combatant in new List<PlayerCharacter>(Fight.Bodies))
            {
                Vector3 CombatantPoint = ToBarrierFrame(Combatant.Position, CombatFrame.FrameOf(Combatant));
                float ReachUnits = Combatant.CreatureSize.GetSpaceRadiusUnits() + PracticeMath.ToUnits(AdjacentGapFeet);
                if (Combatant.CurrentHP > 0 && FallenSection.GetGroundDistance(CombatantPoint) <= ReachUnits)
                {
                    SourceSpell.SourceCastableSpell.ApplyMoment(Fight, SourceSpell, Combatant, LifeSimRequirement.BarrierSectionDestroyedRequirementName, false);
                }
            }
        }

        // True when the creature stands in the space of a standing section and is small enough to shelter in it.
        public bool Shelters(PlayerCharacter Creature)
        {
            CharacterAncestry.CharacterSizes Size = Creature.CreatureSize.GetSize();
            if (Form.ShelterCoverBonus == 0 || Size > CharacterAncestry.CharacterSizes.Medium || (Size == CharacterAncestry.CharacterSizes.Medium && !Creature.Combat.Prone))
            {
                return false;
            }

            Vector3 CreaturePoint = ToBarrierFrame(Creature.Position, CombatFrame.FrameOf(Creature));
            foreach (BarrierSection Section in ListSection)
            {
                if (!Section.IsDestroyed && Section.GetGroundDistance(CreaturePoint) <= 0f)
                {
                    return true;
                }
            }

            return false;
        }

        // A barrier that stays once the encounter is over, as a wall of stone, becomes part of the world: each standing section is a wall piece of its chunk, or
        // floor pieces for a flat one, saved with it, with the colour of its look.
        public void LeaveInWorld()
        {
            foreach (BarrierSection Section in ListSection)
            {
                if (Section.IsDestroyed)
                {
                    continue;
                }

                foreach (BoxVolume SectionBox in Section.GetBoxes())
                {
                    BuildingItem Piece = new BuildingItem();
                    Piece.Kind = BuildingKind.Wall;
                    if (Section.Orientation == BarrierSection.Orientations.Flat)
                    {
                        Piece.Kind = BuildingKind.Floor;
                    }

                    Piece.Body = SectionBox;
                    Piece.Swatch = EncounterSpellBarrierDrawing.GetLookSwatch(Form.Look);
                    Frame.LooseBuildings.Add(Piece);
                }
            }

            WorldStream.QueueChunkSave(Frame);
        }

        public bool HasFlightSaveThisRound(PlayerCharacter Flyer, int Round)
        {
            int SavedRound;
            return DicFlightSaveRoundByFlyer.TryGetValue(Flyer, out SavedRound) && SavedRound == Round;
        }

        public StrikeDegree GetFlightSaveDegree(PlayerCharacter Flyer)
        {
            return DicFlightSaveDegreeByFlyer[Flyer];
        }

        public void KeepFlightSave(PlayerCharacter Flyer, int Round, StrikeDegree Degree)
        {
            DicFlightSaveRoundByFlyer[Flyer] = Round;
            DicFlightSaveDegreeByFlyer[Flyer] = Degree;
        }

        public bool HasStandingSection()
        {
            foreach (BarrierSection Section in ListSection)
            {
                if (!Section.IsDestroyed)
                {
                    return true;
                }
            }

            return false;
        }

        // A point of another chunk in the frame of the barrier.
        public Vector3 ToBarrierFrame(Vector3 Point, MapInfo PointFrame)
        {
            if (PointFrame == Frame || PointFrame == null || Frame == null)
            {
                return Point;
            }

            return ChunkOrigin.Rebase(Point, PointFrame, Frame);
        }

        // The standing section the segment between the two points, in the frame of the barrier, passes through first from its start. Null when it passes through none.
        public BarrierSection GetCrossedSection(Vector3 From, Vector3 To)
        {
            BarrierSection Nearest = null;
            float NearestDistance = float.MaxValue;
            foreach (BarrierSection Section in ListSection)
            {
                if (Section.IsDestroyed || !Section.IsCrossedBy(From, To))
                {
                    continue;
                }

                float Distance = Vector3.Distance(From, Section.GetCenter());
                if (Distance < NearestDistance)
                {
                    Nearest = Section;
                    NearestDistance = Distance;
                }
            }

            return Nearest;
        }

        // What a creature with the vision sees through the barrier along the segment between the two points: clearly when it passes through no standing section.
        public SpellBarrierForm.Sights GetSightAcross(CreatureVision.Visions Vision, Vector3 From, Vector3 To)
        {
            if (GetCrossedSection(From, To) == null)
            {
                return SpellBarrierForm.Sights.Clear;
            }

            return Form.GetSight(Vision);
        }

        // True when the barrier stops the effects along the segment between the two points, as an attack or a spell.
        public bool BlocksEffectAcross(Vector3 From, Vector3 To)
        {
            return Form.BlocksEffect && GetCrossedSection(From, To) != null;
        }

        // The circumstance bonus to AC the barrier gives against an effect along the segment between the two points.
        public int GetCoverAcross(Vector3 From, Vector3 To)
        {
            if (Form.CoverBonus == 0 || GetCrossedSection(From, To) == null)
            {
                return 0;
            }

            return Form.CoverBonus;
        }

        // True when a standing section reaches into the space of radius given around the point, in the frame of the barrier.
        public bool OverlapsSpace(Vector3 Point, float RadiusUnits)
        {
            foreach (BarrierSection Section in ListSection)
            {
                if (!Section.IsDestroyed && Section.GetGroundDistance(Point) < RadiusUnits)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Pushes the creatures standing where the barrier stands out of it, the way they stand from its middle, as a stalagmite that rises under them.
        /// </summary>
        public void PushOutCreatures(Skirmish Fight)
        {
            OverworldEncounter Encounter = SourceSpell.SpellUser.Combat.CombatEncounter;
            if (Encounter == null || ListSection.Count == 0)
            {
                return;
            }

            Vector3 Middle = ListSection[0].GetCenter();
            float FarthestUnits = 0f;
            foreach (BarrierSection Section in ListSection)
            {
                foreach (BoxVolume SectionBox in Section.GetBoxes())
                {
                    FarthestUnits = Math.Max(FarthestUnits, new Vector2(SectionBox.Width, SectionBox.Length).Length() * .5f);
                }
            }

            foreach (PlayerCharacter Combatant in new List<PlayerCharacter>(Fight.Bodies))
            {
                Vector3 CombatantPoint = ToBarrierFrame(Combatant.Position, CombatFrame.FrameOf(Combatant));
                if (Combatant.CurrentHP <= 0 || !OverlapsSpace(CombatantPoint, Combatant.CreatureSize.GetSpaceRadiusUnits()))
                {
                    continue;
                }

                Vector3 Away = CombatantPoint - Middle;
                Away.Z = 0f;
                if (Away.LengthSquared() < .01f)
                {
                    Away = Vector3.UnitX;
                }

                float Outward = FarthestUnits + Combatant.CreatureSize.GetSpaceRadiusUnits() - Away.Length();
                int Steps = Math.Max(1, (int)Math.Ceiling(Outward / PracticeMath.ToUnits(5f)));
                Encounter.ForceCombatantMovement(SourceSpell.SpellUser, Combatant, Away, Steps, false, null);
            }
        }

        // The boxes of the standing sections, for the physics. The sections that stop nothing, as fire, give none.
        public List<BoxVolume> GetSolidBoxes()
        {
            List<BoxVolume> ListBox = new List<BoxVolume>();
            if (!Form.BlocksMovement)
            {
                return ListBox;
            }

            foreach (BarrierSection Section in ListSection)
            {
                if (!Section.IsDestroyed)
                {
                    ListBox.AddRange(Section.GetBoxes());
                }
            }

            return ListBox;
        }

        /// <summary>
        /// The ground a laid barrier gives walkers, in the frame of the barrier: each standing section as a ramp from one end to the other, two triangles, over the
        /// steps a creature walks up, as a bridge or stairs paths can lead along. Empty for an upright barrier or one that doesn't stop creatures.
        /// </summary>
        public List<NavTriangle> GetWalkSurfaces()
        {
            List<NavTriangle> ListSurface = new List<NavTriangle>();
            if (!IsLaid || !Form.BlocksMovement)
            {
                return ListSurface;
            }

            foreach (BarrierSection Section in ListSection)
            {
                if (Section.IsDestroyed)
                {
                    continue;
                }

                Vector3 Along = Section.End - Section.Start;
                Vector3 Across = Vector3.Normalize(new Vector3(-Along.Y, Along.X, 0f)) * (Section.SpanUnits * .5f);
                // Wound as the ground of the chunks is (BuildingZones).
                ListSurface.Add(new NavTriangle(Section.Start - Across, Section.Start + Across, Section.End + Across, NavArea.Ground));
                ListSurface.Add(new NavTriangle(Section.Start - Across, Section.End + Across, Section.End - Across, NavArea.Ground));
            }

            return ListSurface;
        }

        // The steps of the standing sections of a laid barrier that stops creatures, as a bridge or stairs creatures walk on. Empty otherwise.
        public List<BoxVolume> GetWalkSteps()
        {
            List<BoxVolume> ListStep = new List<BoxVolume>();
            if (!IsLaid || !Form.BlocksMovement)
            {
                return ListStep;
            }

            foreach (BarrierSection Section in ListSection)
            {
                if (!Section.IsDestroyed)
                {
                    ListStep.AddRange(Section.GetBoxes());
                }
            }

            return ListStep;
        }
    }
}
