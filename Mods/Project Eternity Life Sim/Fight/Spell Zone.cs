using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The area a spell leaves on the field while it lasts: the area it was cast in, or an emanation that follows its user.
    // The skills of the spell act on the creatures that enter it, and on those that start or end a turn in it. Its ground can be difficult terrain.
    // A zone can also give what the spell gives, such as a bonus, to the creatures standing in it, and only while they stand in it.
    public class SpellZone
    {
        // How much closer a repelled creature can come without it counting, as when it turns around.
        private const float RepelledSlackUnits = 2f;
        // How close to each other the points of a line are for the zones it passes through.
        private const float CrossingStepFeet = 2f;

        // A zone along the barrier of its spell follows its standing sections, as the spaces of a wall of thorns, or its destroyed ones, as rubble.
        public enum BarrierParts : byte { None, Standing, Destroyed }

        // How often entering the zone runs the Spell Zone Enter moment for a creature: once per round, once per move action, as the spaces of a wall of thorns,
        // or each time, as the light beside a wall that dazzles whoever stands there.
        public enum EntryLimits : byte { OncePerRound, OncePerMoveAction, None }

        public readonly ActiveSpell SourceSpell;
        // The area the spell was cast in, in the frame of the chunk it was placed in. Null for an emanation around the spell user.
        private SpellDamageArea PlacedArea;
        // The size of an emanation around the spell user or of a placed area, and the size an emanation takes when the spell user Sustains the spell and leaves when
        // it Sustains it again. 0 for an emanation that keeps its size.
        public readonly int RadiusFeet;
        public readonly int SustainedRadiusFeet;
        // The feet the zone grows each time the spell user Sustains the spell, up to its largest size. 0 for a largest size without limit.
        public readonly int RadiusIncreasePerSustainFeet;
        public readonly int MaxRadiusFeet;
        // True when the creatures standing in the zone that the spell can affect get what the spell gives while they stand in it.
        public readonly bool AffectsCreaturesInside;
        // True when the zone conceals the creatures standing in it, the spell user included, and the creatures outside it from those in it, as smoke.
        public readonly bool Conceals;
        // The zone only counts while this is the option its user last cast or Sustained the spell with, as briars that impede. Empty for a zone that always does.
        public string WhileChoice;
        // The extra feet a creature spends for each foot it moves on the ground in the zone: 1 for difficult terrain, 2 for greater difficult terrain.
        public readonly int ExtraStrideCost;
        // The creatures standing in the zone the last time it was checked. A creature enters the zone when it stands in it and was not there.
        public readonly List<PlayerCharacter> ListInside;
        public readonly EntryLimits EntryLimit;
        // The round in which each creature last entered the zone, and its move action then (CharacterCombat.MoveActionsStarted).
        private readonly Dictionary<PlayerCharacter, int> DicEnteredRoundByCreature;
        private readonly Dictionary<PlayerCharacter, int> DicEnteredMoveActionByCreature;
        // The zone acts on a creature once per turn, and the round and the turn in which it last acted on each creature.
        private readonly bool ActsOncePerTurn;
        private readonly Dictionary<PlayerCharacter, int> DicActedRoundByCreature;
        private readonly Dictionary<PlayerCharacter, int> DicActedTurnByCreature;
        // Which creatures and which moves the difficult terrain of the zone slows.
        public SpellZoneTerrain Terrain;
        // The difficult terrain of the zone is greater difficult terrain where the ground is already difficult without it.
        public bool WorsensTerrain;
        // What the zone is for the creatures whose save against it says so, as ground that slows only those that failed.
        private readonly Dictionary<PlayerCharacter, SpellZoneCreatureState> DicStateByCreature;
        // The 5-foot squares of a zone that is cleared square by square or acts on each square a creature moves into. Null for a zone that counts none.
        public SpellZoneSquares Squares;
        // The trail a creature leaves, in the place of an area. Null for another zone.
        public readonly SpellZoneTrail Trail;
        // The only ground the zone covers, the sides it is entered by, how hard it is to see, and the ground it evens out. Null for a zone without them.
        public SpellZoneGround Ground;
        public SpellZoneEdge Edge;
        public SpellZoneSecrecy Secrecy;
        public SpellZoneLeveling Leveling;
        // What the zone does to the ranged attacks that pass through it. Null for a zone that lets them pass.
        public SpellZoneShots Shots;
        // The zone is full of water, which goes over the head of those in it.
        public bool IsWater;
        // There is nothing to breathe in the zone.
        public bool IsAirless;
        // The way its water flows. Null for still water and for another zone.
        public SpellZoneCurrent Current;
        // Its two pieces lead to each other. Null for another zone.
        public SpellLinkedOpenings Openings;
        // How far the zone goes away from the spell user as each of its turns starts, as a cloud the wind takes. 0 for one that stays.
        public int DriftFeet;
        // The option of the spell its user Sustains it with for the zone to grow, and how many times it grew. Empty for a zone that grows at each Sustain.
        public string GrowthChoice;
        private int GrowthCount;
        // What the creatures it hurt added to its size.
        private int AddedRadiusFeet;
        // The creature an emanation stands around and moves with, and whether the zone holds that creature too. The spell user, held when the spell's area includes it,
        // unless the spell says another, as its target.
        public PlayerCharacter CenterCreature;
        public bool IncludesCenter;
        // The creatures standing in the zone when it appears count as entering it, as those an aura of perfume surrounds.
        public bool ActsWhenPlaced;
        // The lines a spell draws from creature to creature, in the place of an area: the zone doesn't hold the creatures they connect. Null for another zone.
        public readonly SpellAnchorLines Lines;
        // The sections of the spell's barrier the zone follows, and how far it reaches past their foot. None for a zone that doesn't follow a barrier.
        public readonly BarrierParts AlongBarrier;
        private readonly float BarrierReachUnits;

        // An area that stays where it was placed. RadiusFeet: its size as it is placed, for one that grows each time the spell user Sustains the spell.
        public SpellZone(ActiveSpell SourceSpell, SpellDamageArea PlacedArea, int RadiusFeet, int RadiusIncreasePerSustainFeet, int MaxRadiusFeet, SpellZoneRules Rules)
            : this(SourceSpell, Rules)
        {
            this.PlacedArea = PlacedArea;
            this.RadiusFeet = RadiusFeet;
            this.RadiusIncreasePerSustainFeet = RadiusIncreasePerSustainFeet;
            this.MaxRadiusFeet = MaxRadiusFeet;
        }

        // An emanation around the spell user, which moves with it.
        public SpellZone(ActiveSpell SourceSpell, int RadiusFeet, int SustainedRadiusFeet, int RadiusIncreasePerSustainFeet, int MaxRadiusFeet, SpellZoneRules Rules)
            : this(SourceSpell, Rules)
        {
            this.RadiusFeet = RadiusFeet;
            this.SustainedRadiusFeet = SustainedRadiusFeet;
            this.RadiusIncreasePerSustainFeet = RadiusIncreasePerSustainFeet;
            this.MaxRadiusFeet = MaxRadiusFeet;
        }

        // A zone along the barrier of its spell: the ground of its sections, and as far past them as it reaches.
        public SpellZone(ActiveSpell SourceSpell, BarrierParts AlongBarrier, float BarrierReachUnits, SpellZoneRules Rules)
            : this(SourceSpell, Rules)
        {
            this.AlongBarrier = AlongBarrier;
            this.BarrierReachUnits = BarrierReachUnits;
        }

        // The trail a creature leaves as it moves.
        public SpellZone(ActiveSpell SourceSpell, SpellZoneTrail Trail, SpellZoneRules Rules)
            : this(SourceSpell, Rules)
        {
            this.Trail = Trail;
        }

        // The lines a spell draws from creature to creature, which follow them.
        public SpellZone(ActiveSpell SourceSpell, SpellAnchorLines Lines, SpellZoneRules Rules)
            : this(SourceSpell, Rules)
        {
            this.Lines = Lines;
        }

        private SpellZone(ActiveSpell SourceSpell, SpellZoneRules Rules)
        {
            this.SourceSpell = SourceSpell;
            CenterCreature = SourceSpell.SourceCastableSpell.GetPerformer();
            IncludesCenter = SourceSpell.CastSpell.AreaIncludesSpellUser;
            ExtraStrideCost = Rules.ExtraStrideCost;
            AffectsCreaturesInside = Rules.AffectsCreaturesInside;
            Conceals = Rules.Conceals;
            EntryLimit = Rules.EntryLimit;
            ActsOncePerTurn = Rules.ActsOncePerTurn;
            WhileChoice = string.Empty;
            GrowthChoice = string.Empty;
            Terrain = new SpellZoneTerrain(SpellZoneTerrain.SlowedCreatures.Everyone, SpellZoneTerrain.SlowedMoves.Ground);
            DicStateByCreature = new Dictionary<PlayerCharacter, SpellZoneCreatureState>();
            ListInside = new List<PlayerCharacter>();
            DicEnteredRoundByCreature = new Dictionary<PlayerCharacter, int>();
            DicEnteredMoveActionByCreature = new Dictionary<PlayerCharacter, int>();
            DicActedRoundByCreature = new Dictionary<PlayerCharacter, int>();
            DicActedTurnByCreature = new Dictionary<PlayerCharacter, int>();
        }

        // The barrier of the spell the zone follows, which acts from where it stands, as the mouths of a wall of flesh. Null for a zone that follows none.
        public SpellBarrier GetFollowedBarrier()
        {
            if (AlongBarrier == BarrierParts.None || SourceSpell.ListBarrier.Count == 0)
            {
                return null;
            }

            return SourceSpell.ListBarrier[0];
        }

        // True for an emanation, which moves with the creature at its center.
        public bool FollowsCreature()
        {
            return PlacedArea == null && AlongBarrier == BarrierParts.None && Trail == null && Lines == null;
        }

        public bool FollowsSpellUser()
        {
            return FollowsCreature() && CenterCreature == SourceSpell.SpellUser;
        }

        // The zone stays where it was placed until its user moves it.
        public bool IsPlaced()
        {
            return PlacedArea != null;
        }

        public void MoveBy(Vector3 Offset)
        {
            PlacedArea = PlacedArea.CreateMoved(Offset);
            if (Squares != null)
            {
                Squares.MoveBy(Offset);
            }
        }

        public void Grow()
        {
            if (GrowthChoice.Length == 0 || SourceSpell.LastChoice == GrowthChoice)
            {
                GrowthCount++;
            }
        }

        // The zone grows by some feet, up to a size.
        public void GrowBy(int Feet, int MaximumFeet)
        {
            AddedRadiusFeet += Math.Max(0, Math.Min(Feet, MaximumFeet - GetRadiusFeet()));
        }

        // The size of the zone, with what the creatures it hurt added to it.
        public int GetRadiusFeet()
        {
            return AddedRadiusFeet + GetSustainedRadiusFeet();
        }

        // It grows each time the spell user Sustains the spell, or an emanation alternates between its two sizes.
        private int GetSustainedRadiusFeet()
        {
            if (RadiusIncreasePerSustainFeet > 0)
            {
                int GrownRadiusFeet = RadiusFeet + RadiusIncreasePerSustainFeet * GrowthCount;
                if (MaxRadiusFeet > 0 && GrownRadiusFeet > MaxRadiusFeet)
                {
                    return MaxRadiusFeet;
                }

                return GrownRadiusFeet;
            }

            if (SustainedRadiusFeet > 0 && SourceSpell.SustainCount % 2 == 1)
            {
                return SustainedRadiusFeet;
            }

            return RadiusFeet;
        }

        // True when Sustaining the spell changes the size of the zone: it alternates between two sizes, or it grows and has not reached its largest size.
        public bool ChangesOnSustain()
        {
            if (SustainedRadiusFeet > 0)
            {
                return true;
            }

            return RadiusIncreasePerSustainFeet > 0 && (MaxRadiusFeet == 0 || GetRadiusFeet() < MaxRadiusFeet);
        }

        // The area of the zone in the frame of the map given. An emanation stands around the creature at its center where it is now.
        public SpellDamageArea GetArea(MapInfo Frame)
        {
            if (Lines != null)
            {
                return Lines.GetArea(Frame);
            }

            if (PlacedArea == null)
            {
                return new SpellDamageArea(Frame, CombatFrame.PositionIn(CenterCreature, Frame), OverworldEncounter.GetEmanationUnits(CenterCreature, GetRadiusFeet()));
            }

            return GetPlacedArea().InFrame(Frame);
        }

        // The area of a zone that stays where it was placed, in the frame of the chunk it was placed in, which its squares are counted in.
        public SpellDamageArea GetPlacedArea()
        {
            if (RadiusIncreasePerSustainFeet > 0 || AddedRadiusFeet > 0)
            {
                return PlacedArea.CreateWithSize(PracticeMath.ToUnits(GetRadiusFeet()));
            }

            return PlacedArea;
        }

        // The position, in the frame of the map given, in the frame of the chunk the zone was placed in.
        public Vector3 GetPlacedPosition(Vector3 Position, MapInfo Frame)
        {
            if (Frame == PlacedArea.Frame || Frame == null || PlacedArea.Frame == null)
            {
                return Position;
            }

            return ChunkOrigin.Rebase(Position, Frame, PlacedArea.Frame);
        }

        // True when the living creature stands in the zone. An emanation leaves out the creatures the one at its center has no line of effect to, and that one unless
        // the spell affects it. Lines leave out the creatures they connect.
        public bool Contains(Skirmish Fight, PlayerCharacter Creature)
        {
            if (Creature.CurrentHP <= 0 || Creature.Combat.Dead)
            {
                return false;
            }

            // An illusion does nothing to one that sees through it.
            if (IllusionExamination.IsDisbelieved(SourceSpell, Creature) && !SourceSpell.Disbelief.KeepsActing)
            {
                return false;
            }

            if (FightIsolation.Separates(SourceSpell.SpellUser, Creature) || SpellGlobes.Shields(SourceSpell.ListStoppingGlobe, Creature) || SpellGlobes.KeepsOut(Fight, SourceSpell, Creature))
            {
                return false;
            }

            if (!ContainsSpaceAt(Creature.Position, CombatFrame.FrameOf(Creature), SpellDamageArea.GetLargerSpaceUnits(Creature)))
            {
                return false;
            }

            if (Lines != null)
            {
                return !Lines.HasAnchor(Creature);
            }

            if (!FollowsCreature())
            {
                return true;
            }

            if (Creature == CenterCreature)
            {
                return IncludesCenter;
            }

            return Fight.HasLineOfEffect(CenterCreature, Creature);
        }

        // True when the living creature stands in the area of the zone, whatever the spell can affect, as smoke that hides the spell user too.
        public bool Covers(PlayerCharacter Creature)
        {
            return Creature.CurrentHP > 0 && !Creature.Combat.Dead
                && ContainsSpaceAt(Creature.Position, CombatFrame.FrameOf(Creature), SpellDamageArea.GetLargerSpaceUnits(Creature));
        }

        // True when the creature stands within the distance of the middle of the zone, measured along the ground.
        public bool IsNearCenter(PlayerCharacter Creature, float RangeFeet)
        {
            if (!IsPlaced())
            {
                return false;
            }

            Vector3 PlacedPosition = GetPlacedPosition(Creature.Position, CombatFrame.FrameOf(Creature));
            Vector2 GroundOffset = new Vector2(PlacedPosition.X - PlacedArea.Origin.X, PlacedPosition.Y - PlacedArea.Origin.Y);
            return GroundOffset.Length() <= PracticeMath.ToUnits(RangeFeet);
        }

        // True when the zone is all of its area right now: not a trail, lines, the squares left of it, or the ground along a barrier.
        public bool CoversWholeArea()
        {
            if (WhileChoice.Length > 0 && SourceSpell.LastChoice != WhileChoice)
            {
                return false;
            }

            return Trail == null && Lines == null && Squares == null && Ground == null && AlongBarrier == BarrierParts.None;
        }

        // True when the point, in the frame of the map given, lies in the zone: in its area, on the trail it is, or near enough to the sections of the barrier it follows.
        public bool ContainsPoint(Vector3 Position, MapInfo Frame)
        {
            return ContainsSpaceAt(Position, Frame, 0f);
        }

        // The same for a creature whose middle is on the point, which an area holds by the edge of its space (SpellDamageArea.GetLargerSpaceUnits).
        public bool ContainsSpaceAt(Vector3 Position, MapInfo Frame, float LargerSpaceUnits)
        {
            if ((WhileChoice.Length > 0 && SourceSpell.LastChoice != WhileChoice) || (Ground != null && !Ground.Covers(Position, Frame)))
            {
                return false;
            }

            if (Trail != null)
            {
                return Trail.Contains(Position, Frame);
            }

            if (Squares != null)
            {
                return Squares.Contains(GetPlacedArea(), GetPlacedPosition(Position, Frame));
            }

            if (AlongBarrier == BarrierParts.None)
            {
                return GetArea(Frame).ContainsSpaceAt(Position, LargerSpaceUnits);
            }

            bool FollowsDestroyed = AlongBarrier == BarrierParts.Destroyed;
            foreach (SpellBarrier RaisedBarrier in SourceSpell.ListBarrier)
            {
                Vector3 BarrierPoint = RaisedBarrier.ToBarrierFrame(Position, Frame);
                foreach (BarrierSection Section in RaisedBarrier.ListSection)
                {
                    if (Section.IsDestroyed == FollowsDestroyed && (!FollowsDestroyed || Section.LeavesLeftover) && Section.GetGroundDistance(BarrierPoint) <= BarrierReachUnits)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // True when the straight line between the points, in the frame of the map given, passes through the zone.
        public bool IsCrossed(Vector3 From, Vector3 To, MapInfo Frame)
        {
            int Steps = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Vector3.Distance(From, To) / PracticeMath.ToUnits(CrossingStepFeet))));
            for (int S = 0; S <= Steps; S++)
            {
                if (ContainsPoint(Vector3.Lerp(From, To, S / (float)Steps), Frame))
                {
                    return true;
                }
            }

            return false;
        }

        // True when part of the zone lies in the area: the middle of one of its squares, or its own middle when it counts none.
        public bool Overlaps(SpellDamageArea Area)
        {
            if (Squares == null)
            {
                return IsPlaced() && Area.InFrame(PlacedArea.Frame).Contains(PlacedArea.Origin);
            }

            SpellDamageArea OverlappingArea = Area.InFrame(PlacedArea.Frame);
            foreach (Point Square in Squares.GetSquares(GetPlacedArea()))
            {
                if (OverlappingArea.Contains(Squares.GetCenter(Square)))
                {
                    return true;
                }
            }

            return false;
        }

        // The extra cost for the creature of moving on the ground, or in the air, at the position, a point in the frame of the map given. 0 outside the zone.
        public int GetExtraMoveCost(PlayerCharacter Mover, bool IsFlying, Vector3 Position, MapInfo Frame)
        {
            int ExtraCost = ExtraStrideCost;
            SpellZoneCreatureState MoverState;
            if (DicStateByCreature.TryGetValue(Mover, out MoverState) && MoverState.HasStrideCost)
            {
                ExtraCost = MoverState.StrideCost;
            }

            if (ExtraCost == 0 || IsIgnoredBy(Mover) || !Terrain.Slows(SourceSpell.SpellUser, CenterCreature, Mover, IsFlying) || !ContainsPoint(Position, Frame))
            {
                return 0;
            }

            return ExtraCost;
        }

        // True when the creature can't breathe because it stands in the zone.
        public bool TakesAirFrom(Skirmish Fight, PlayerCharacter Creature)
        {
            if (!IsAirless && (!IsWater || BreathingRules.BreathesInWater(Creature)))
            {
                return false;
            }

            return Contains(Fight, Creature);
        }

        // The extra cost of a move in the water of the zone against its current: that of difficult terrain. The point is in the frame.
        public int GetCurrentCost(PlayerCharacter Mover, Vector3 Way, Vector3 Position, MapInfo Frame)
        {
            if (Current == null || !EncounterWater.IsInWater(Mover) || !ContainsPoint(Position, Frame) || !Current.IsAgainst(GetArea(Frame), Way))
            {
                return 0;
            }

            return 1;
        }

        // True when the terrain a spell of this kind makes doesn't slow the creature.
        private bool IsIgnoredBy(PlayerCharacter Mover)
        {
            foreach (string IgnoredTraitPath in Mover.Combat.ListIgnoredTerrainTraitPath)
            {
                if (SaveEffect.HasTraitName(SourceSpell.CastSpell.ListTraitsRelativePath, IgnoredTraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        public bool SlowsMovement()
        {
            return ExtraStrideCost > 0 || DicStateByCreature.Count > 0 || Current != null;
        }

        // What the zone is for the creature from now on: the zone keeps it, and the result of the creature's save changes it.
        public SpellZoneCreatureState GetCreatureState(PlayerCharacter Creature)
        {
            SpellZoneCreatureState CreatureState;
            if (!DicStateByCreature.TryGetValue(Creature, out CreatureState))
            {
                CreatureState = new SpellZoneCreatureState();
                DicStateByCreature.Add(Creature, CreatureState);
            }

            return CreatureState;
        }

        // True when the creature can't move into the zone, as one that believes in the dangers it sees there. One already inside can leave.
        public bool Bars(PlayerCharacter Creature)
        {
            SpellZoneCreatureState CreatureState;
            return DicStateByCreature.TryGetValue(Creature, out CreatureState) && CreatureState.IsBarred;
        }

        // The creature that was leaving the zone doesn't get out. A walk ends as it notices it (EncounterGroundMovement). In real time, where a creature goes where it
        // wants, the zone pulls it back at once.
        public void Hold(PlayerCharacter Creature, Skirmish Fight)
        {
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter != null && Encounter.RealTime)
            {
                Vector3 Inward = GetArea(CombatFrame.FrameOf(Creature)).GetPieceAt(Creature.Position).Origin - Creature.Position;
                Inward.Z = 0f;
                Encounter.ForceCombatantMovement(SourceSpell.SpellUser, Creature, Inward, 1, false, null);
                KeepInside(Creature);
                return;
            }

            GetCreatureState(Creature).IsHeld = true;
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" can't get out of ").AddAction(SourceSpell.CastSpell.Name).AddText("."));
        }

        public bool Holds(PlayerCharacter Creature)
        {
            SpellZoneCreatureState CreatureState;
            return DicStateByCreature.TryGetValue(Creature, out CreatureState) && CreatureState.IsHeld;
        }

        // The creature is back in the zone, which it never left: it didn't enter it again.
        public void KeepInside(PlayerCharacter Creature)
        {
            GetCreatureState(Creature).IsHeld = false;
            if (!ListInside.Contains(Creature))
            {
                ListInside.Add(Creature);
            }
        }

        // True when the creature would come closer to the user of the spell, which keeps it away. The points are in the frame.
        public bool RepelsFrom(PlayerCharacter Creature, Vector3 Start, Vector3 Point, MapInfo Frame)
        {
            SpellZoneCreatureState CreatureState;
            if (!DicStateByCreature.TryGetValue(Creature, out CreatureState) || !CreatureState.IsRepelled)
            {
                return false;
            }

            Vector3 SpellUserPosition = CombatFrame.PositionIn(SourceSpell.SpellUser, Frame);
            return Vector3.Distance(Point, SpellUserPosition) < Vector3.Distance(Start, SpellUserPosition) - RepelledSlackUnits;
        }

        public bool SparesUntilTurnEnd(PlayerCharacter Creature)
        {
            SpellZoneCreatureState CreatureState;
            return DicStateByCreature.TryGetValue(Creature, out CreatureState) && CreatureState.IsSparedUntilTurnEnd;
        }

        // What the zone is for the creature until the end of its turn ends. True when it kept from it what the spell gives.
        public bool EndCreatureTurn(PlayerCharacter Creature)
        {
            SpellZoneCreatureState CreatureState;
            if (!DicStateByCreature.TryGetValue(Creature, out CreatureState))
            {
                return false;
            }

            bool WasSpared = CreatureState.IsSparedUntilTurnEnd;
            CreatureState.EndTurn();
            return WasSpared;
        }

        // True when the creature clears the squares it leaves during the move action it is in.
        public bool IsClearingSquares(PlayerCharacter Creature)
        {
            SpellZoneCreatureState CreatureState;
            return DicStateByCreature.TryGetValue(Creature, out CreatureState) && CreatureState.ClearingMoveAction == Creature.Combat.MoveActionsStarted;
        }

        // Keeps the creatures standing in the zone as it appears: they did not enter it.
        public void AddCreaturesInside(Skirmish Fight)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Contains(Fight, Combatant))
                {
                    ListInside.Add(Combatant);
                }

                if (Squares != null)
                {
                    Squares.PlaceCreature(Combatant, Squares.GetSquare(GetPlacedPosition(Combatant.Position, CombatFrame.FrameOf(Combatant))));
                }
            }
        }

        // The zone moved onto the creatures standing in it now: they did not enter it. A zone that gives what the spell gives still notes them as they come and go.
        public void TakeCreaturesInside(Skirmish Fight)
        {
            if (!AffectsCreaturesInside)
            {
                ListInside.Clear();
                AddCreaturesInside(Fight);
            }
        }

        // Updates the creatures standing in the zone, and adds those that entered it and those that left it since the last update to the lists.
        public void UpdateCreaturesInside(Skirmish Fight, List<PlayerCharacter> ListEntered, List<PlayerCharacter> ListLeft)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsInside = Contains(Fight, Combatant);
                bool WasInside = ListInside.Contains(Combatant);
                if (WasInside && !IsInside)
                {
                    ListInside.Remove(Combatant);
                    ListLeft.Add(Combatant);
                }
                else if (IsInside && !WasInside)
                {
                    ListInside.Add(Combatant);
                    ListEntered.Add(Combatant);
                }
            }
        }

        // True when the creature already entered the zone in a way that keeps this entry from running the Spell Zone Enter moment again: the same round, or the
        // same move action.
        public bool IsRepeatedEntry(PlayerCharacter Creature, int Round)
        {
            int EnteredRound;
            int EnteredMoveAction;
            switch (EntryLimit)
            {
                case EntryLimits.OncePerRound:
                    return DicEnteredRoundByCreature.TryGetValue(Creature, out EnteredRound) && EnteredRound == Round;

                case EntryLimits.OncePerMoveAction:
                    return DicEnteredMoveActionByCreature.TryGetValue(Creature, out EnteredMoveAction) && EnteredMoveAction == Creature.Combat.MoveActionsStarted;

                default:
                    return false;
            }
        }

        // True when the zone, which acts on a creature once per turn, already acted on this one during the turn in progress, or when it lets go of the creature for it.
        public bool HasActedThisTurn(PlayerCharacter Creature, int Round, int Turn)
        {
            SpellZoneCreatureState CreatureState;
            if (DicStateByCreature.TryGetValue(Creature, out CreatureState) && CreatureState.IgnoredRound == Round && CreatureState.IgnoredTurn == Turn)
            {
                return true;
            }

            int ActedRound;
            return ActsOncePerTurn && DicActedRoundByCreature.TryGetValue(Creature, out ActedRound) && ActedRound == Round && DicActedTurnByCreature[Creature] == Turn;
        }

        public void RecordAction(PlayerCharacter Creature, int Round, int Turn)
        {
            DicActedRoundByCreature[Creature] = Round;
            DicActedTurnByCreature[Creature] = Turn;
        }

        public void RecordEntry(PlayerCharacter Creature, int Round)
        {
            DicEnteredRoundByCreature[Creature] = Round;
            DicEnteredMoveActionByCreature[Creature] = Creature.Combat.MoveActionsStarted;
        }
    }
}
