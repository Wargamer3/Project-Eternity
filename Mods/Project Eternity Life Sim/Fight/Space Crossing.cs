using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a creature passes through during a move, as a spell lets it: the space of creatures on its way, and the barriers it can see through. Nothing pushes their
    /// bodies apart until the move is over. The move can't end in there: one that would, as when something stops it, ends where the mover last stood outside.
    /// </summary>
    public sealed class SpaceCrossing
    {
        // A walk ends within this distance of its goal, in world units.
        private const float WalkTolerance = 2f;

        private readonly PlayerCharacter Mover;
        // From the first on the way to the last. Empty for a move that passes through none.
        private readonly List<PlayerCharacter> ListCrossedCreature;
        // The lasting spell that lets its creature pass through others, which acts on the one it passes through. Null for a move whose rules allow it.
        private readonly ActiveSpell CrossingSpell;
        private readonly List<SpellBarrier> ListCrossedBarrier;
        // Those that don't stop the mover, as small underlings, or anyone for a swarm.
        private readonly List<PlayerCharacter> ListUnderfootCreature;
        // The spell whose user goes through the spaces with a check, and the degree against each of them. Null for a move that needs no check.
        private readonly ActiveSpell ShoulderingSpell;
        private readonly Dictionary<PlayerCharacter, StrikeDegree> DicDegreeByCreature;
        // The check is an Acrobatics one against Reflex, to slip past the creature, instead of an Athletics one against Fortitude, to move it aside.
        private readonly bool IsTumbling;
        // The spell whose move goes through every creature, which acts on each of them. Null for any other move.
        private readonly ActiveSpell PassingSpell;
        // The allies on the way are in the space where the move ends, and Step out of it once it is over (MakingRoom).
        private bool AlliesMakeRoom;
        // Those whose space the mover went into.
        private readonly List<PlayerCharacter> ListEnteredCreature;
        // The first creature that stood its ground against the check, which stops the move. Null when none did.
        private PlayerCharacter BarringCreature;
        private bool IsOpen;
        // The mover already rolled past the creature it tumbles through.
        private bool HasRolled;
        private bool HasOutsidePosition;
        // In the world.
        private Vector3 OutsidePosition;

        // True once the mover came out of the space of the creature after it went in.
        public bool HasPassed { get; private set; }

        // A move that passes through nothing.
        public SpaceCrossing(PlayerCharacter Mover)
            : this(Mover, new List<PlayerCharacter>(), null, null, null, false)
        {
        }

        private SpaceCrossing(PlayerCharacter Mover, List<PlayerCharacter> ListCrossedCreature, ActiveSpell CrossingSpell, ActiveSpell PassingSpell, ActiveSpell ShoulderingSpell,
            bool IsTumbling)
        {
            this.PassingSpell = PassingSpell;
            this.IsTumbling = IsTumbling;
            this.Mover = Mover;
            this.ListCrossedCreature = ListCrossedCreature;
            this.CrossingSpell = CrossingSpell;
            this.ShoulderingSpell = ShoulderingSpell;
            ListCrossedBarrier = new List<SpellBarrier>();
            ListUnderfootCreature = GetUnderfootCreatures(Mover);
            DicDegreeByCreature = new Dictionary<PlayerCharacter, StrikeDegree>();
            ListEnteredCreature = new List<PlayerCharacter>();
            if (Mover.Combat.CombatEncounter != null)
            {
                AddDisbelievedBarriers(Mover.Combat.CombatEncounter.Fight);
            }
        }

        // What a Stride or a Fly of the mover toward the destination would pass through, with the move it was granted or with a spell that lasts on it.
        public static SpaceCrossing GetCrossingToward(Skirmish Fight, PlayerCharacter Mover, Vector3 Destination)
        {
            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Mover);
            GrantedMoveRules.Crossings AllowedCrossing = GrantedMoveRules.Crossings.Nothing;
            if (Move != null)
            {
                AllowedCrossing = Move.Rules.Crossing;
            }

            ActiveSpell CrossingSpell = null;
            if (AllowedCrossing == GrantedMoveRules.Crossings.Nothing)
            {
                CrossingSpell = Mover.ActiveSpells.GetCrossingSpell(Fight.Round);
            }

            ActiveSpell PassingSpell = null;
            ActiveSpell ShoulderingSpell = null;
            List<PlayerCharacter> ListCrossedCreature = new List<PlayerCharacter>();
            if (AllowedCrossing == GrantedMoveRules.Crossings.EveryCreature)
            {
                PassingSpell = Move.SourceSpell;
                ListCrossedCreature = GetCreaturesOnTheWay(Fight, Mover, Destination, false);
            }
            else if (AllowedCrossing == GrantedMoveRules.Crossings.AlliesMakingRoom)
            {
                ListCrossedCreature = MakingRoom.GetAlliesAt(Mover.Combat.CombatEncounter, Mover, Destination);
            }
            else if (AllowedCrossing == GrantedMoveRules.Crossings.EnemiesByAthletics)
            {
                ShoulderingSpell = Move.SourceSpell;
                ListCrossedCreature = GetCreaturesOnTheWay(Fight, Mover, Destination, true);
            }
            else if (AllowedCrossing == GrantedMoveRules.Crossings.OneEnemy || AllowedCrossing == GrantedMoveRules.Crossings.OneEnemyByAcrobatics || CrossingSpell != null)
            {
                if (AllowedCrossing == GrantedMoveRules.Crossings.OneEnemyByAcrobatics)
                {
                    ShoulderingSpell = Move.SourceSpell;
                }

                ListCrossedCreature = GetCreaturesOnTheWay(Fight, Mover, Destination, true);
                if (ListCrossedCreature.Count > 1)
                {
                    ListCrossedCreature.RemoveRange(1, ListCrossedCreature.Count - 1);
                }

                // The one whose space the move ends in is on the way too.
                PlayerCharacter EndCreature = SpaceSharing.GetSharedCreatureAt(Fight, Mover, Destination);
                if (ListCrossedCreature.Count == 0 && EndCreature != null)
                {
                    ListCrossedCreature.Add(EndCreature);
                }
            }

            bool IsTumbling = AllowedCrossing == GrantedMoveRules.Crossings.OneEnemyByAcrobatics;
            SpaceCrossing Crossing = new SpaceCrossing(Mover, ListCrossedCreature, CrossingSpell, PassingSpell, ShoulderingSpell, IsTumbling);
            if (Move != null && Move.Rules.CrossesClearBarriers)
            {
                Crossing.AddClearBarriers(Fight);
            }

            if (AllowedCrossing == GrantedMoveRules.Crossings.AlliesMakingRoom)
            {
                Crossing.AlliesMakeRoom = true;
            }

            return Crossing;
        }

        // The illusory walls the mover knows aren't there.
        private void AddDisbelievedBarriers(Skirmish Fight)
        {
            foreach (SpellBarrier StandingBarrier in Fight.GetSpellBarriers())
            {
                if (IllusionExamination.IsDisbelieved(StandingBarrier.SourceSpell, Mover))
                {
                    ListCrossedBarrier.Add(StandingBarrier);
                }
            }
        }

        // The upright barriers that stop creatures and that the mover sees through. The ground of a laid one, as a bridge, still carries it.
        private void AddClearBarriers(Skirmish Fight)
        {
            foreach (SpellBarrier StandingBarrier in Fight.GetSpellBarriers())
            {
                bool IsOpaque = StandingBarrier.Form.GetSight(CreatureVision.GetVision(Mover)) == SpellBarrierForm.Sights.Opaque;
                if (StandingBarrier.Form.BlocksMovement && !StandingBarrier.IsLaid && !IsOpaque && !ListCrossedBarrier.Contains(StandingBarrier))
                {
                    ListCrossedBarrier.Add(StandingBarrier);
                }
            }
        }

        // The creatures, or only the enemies, whose space the straight line to the destination goes through between its two ends, from the first to the last.
        private static List<PlayerCharacter> GetCreaturesOnTheWay(Skirmish Fight, PlayerCharacter Mover, Vector3 Destination, bool OnlyEnemies)
        {
            List<PlayerCharacter> ListCreature = new List<PlayerCharacter>();
            List<float> ListProgress = new List<float>();
            Vector3 Way = Destination - Mover.Position;
            float LengthSquared = Way.LengthSquared();
            if (LengthSquared < 1f)
            {
                return ListCreature;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsAllowed = !OnlyEnemies || Fight.Relations.IsHostile(Mover, Combatant);
                if (Combatant == Mover || Combatant.CurrentHP <= 0 || !IsAllowed || Combatant.Combat.HasFlag(ConditionRules.TakesNoSpaceFlag))
                {
                    continue;
                }

                float Progress = Vector3.Dot(CombatFrame.PositionSeenBy(Mover, Combatant) - Mover.Position, Way) / LengthSquared;
                if (Progress > 0f && Progress < 1f && IsInMiddleOf(Mover, Mover.Position + Way * Progress, Combatant))
                {
                    int CreatureIndex = 0;
                    while (CreatureIndex < ListProgress.Count && ListProgress[CreatureIndex] <= Progress)
                    {
                        CreatureIndex++;
                    }

                    ListProgress.Insert(CreatureIndex, Progress);
                    ListCreature.Insert(CreatureIndex, Combatant);
                }
            }

            return ListCreature;
        }

        // True when the point is in the space the creature takes itself, not only too close to it for the mover to stand there.
        private static bool IsInMiddleOf(PlayerCharacter Mover, Vector3 Point, PlayerCharacter Creature)
        {
            Vector3 Offset = CombatFrame.PositionSeenBy(Mover, Creature) - Point;
            return Math.Abs(Offset.Z) < PhysicsManager.CharacterLength && new Vector2(Offset.X, Offset.Y).Length() < Creature.CreatureSize.GetSpaceRadiusUnits();
        }

        // Null for a move that passes through no creature.
        public PlayerCharacter GetFirstCreature()
        {
            if (ListCrossedCreature.Count == 0)
            {
                return null;
            }

            return ListCrossedCreature[0];
        }

        public bool PassesThrough(PlayerCharacter Creature)
        {
            return ListCrossedCreature.Contains(Creature) || ListUnderfootCreature.Contains(Creature);
        }

        public bool PassesThrough(SpellBarrier Barrier)
        {
            return ListCrossedBarrier.Contains(Barrier);
        }

        private bool PassesThroughSomething()
        {
            return ListCrossedCreature.Count > 0 || ListCrossedBarrier.Count > 0 || ListUnderfootCreature.Count > 0;
        }

        // One Athletics check against the Fortitude DC of each creature on the way, or an Acrobatics one against its Reflex DC, up to the first one that stands its ground.
        private void ShoulderCreatures(Skirmish Fight)
        {
            int Natural = RandomHelper.Next(20) + 1;
            int Bonus = Mover.Combat.GetAthleticsModifier() - Mover.Combat.CircumstancePenalty("Athletics");
            string SkillName = "Athletics";
            string Save = "Fortitude";
            string Verb = " charges at ";
            string ActionName = string.Empty;
            if (IsTumbling)
            {
                Bonus = Mover.Combat.GetAcrobaticsModifier() - Mover.Combat.CircumstancePenalty("Acrobatics");
                SkillName = "Acrobatics";
                Save = "Reflex";
                Verb = " tumbles at ";
                ActionName = "Tumble Through";
            }

            List<PlayerCharacter> ListCreatureOnTheWay = new List<PlayerCharacter>(ListCrossedCreature);
            ListCrossedCreature.Clear();
            for (int C = 0; C < ListCreatureOnTheWay.Count && BarringCreature == null; C++)
            {
                PlayerCharacter CreatureOnTheWay = ListCreatureOnTheWay[C];
                StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Mover, CreatureOnTheWay, SkillName, Natural, Bonus, 0, SaveDifficulty.GetDC(CreatureOnTheWay, Save), ActionName);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Mover).AddText(Verb).AddCombatant(CreatureOnTheWay).AddText(": ").AddDegree(Degree).AddText("."));
                if (Degree >= StrikeDegree.Success)
                {
                    ListCrossedCreature.Add(CreatureOnTheWay);
                    DicDegreeByCreature.Add(CreatureOnTheWay, Degree);
                }
                else
                {
                    BarringCreature = CreatureOnTheWay;
                }
            }
        }

        // True once the mover is up against a creature that stood its ground, where its move ends.
        public bool IsBarred()
        {
            return BarringCreature != null && BarringCreature.CurrentHP > 0 && OverworldEncounter.IsInSpaceOf(Mover, Mover.Position, BarringCreature, -WalkTolerance);
        }

        /// <summary>The move starts: the bodies it passes through stop pushing the mover's.</summary>
        public void Open(Skirmish Fight)
        {
            if (ShoulderingSpell != null)
            {
                ShoulderCreatures(Fight);
            }

            if (!PassesThroughSomething())
            {
                return;
            }

            IsOpen = true;
            if (IsTumbling)
            {
                Mover.Animation.Roll.PrepareClips();
            }

            if (Mover.Movement.PhysicsDriven)
            {
                OpenPassage();
            }

            Follow();
        }

        // Until it is closed, the sweeps of the mover's body don't meet what it passes through either.
        public void OpenPassage()
        {
            foreach (PlayerCharacter CrossedCreature in ListCrossedCreature)
            {
                Mover.Movement.Physics.PassThrough(Mover, CrossedCreature);
            }

            foreach (PlayerCharacter UnderfootCreature in ListUnderfootCreature)
            {
                Mover.Movement.Physics.PassThrough(Mover, UnderfootCreature);
            }

            foreach (SpellBarrier CrossedBarrier in ListCrossedBarrier)
            {
                Mover.Movement.Physics.PassThrough(Mover, CrossedBarrier);
            }
        }

        public void ClosePassage()
        {
            Mover.Movement.Physics.StopPassing(Mover);
        }

        /// <summary>Notes where the mover is as it moves.</summary>
        public void Follow()
        {
            if (!IsOpen)
            {
                return;
            }

            foreach (PlayerCharacter CrossedCreature in ListCrossedCreature)
            {
                RollPast(CrossedCreature);
                if (IsInMiddleOf(Mover, Mover.Position, CrossedCreature) && !ListEnteredCreature.Contains(CrossedCreature))
                {
                    ListEnteredCreature.Add(CrossedCreature);
                }
            }

            if (!Holds(Mover.Position))
            {
                HasPassed = ListEnteredCreature.Count > 0;
                HasOutsidePosition = true;
                OutsidePosition = ChunkOrigin.ModelWorld(Mover.Position, ChunkOrigin.Shift(CombatFrame.FrameOf(Mover)));
            }
        }

        // One that tumbles through the space of a foe rolls there, low as it goes by it.
        private void RollPast(PlayerCharacter CrossedCreature)
        {
            Vector3 Way = CombatFrame.PositionSeenBy(Mover, CrossedCreature) - Mover.Position;
            if (IsTumbling && !HasRolled && new Vector2(Way.X, Way.Y).Length() <= Mover.Animation.Roll.GetLeadUnits())
            {
                HasRolled = true;
                Mover.Animation.Roll.Begin();
            }
        }

        // True for a point in the space of the creature or in a barrier the move passes through, where it can't end.
        public bool Holds(Vector3 Point)
        {
            // The allies on the way make room for it, and it can end its move in the space of some of the others.
            if (AlliesMakeRoom)
            {
                return false;
            }

            Skirmish Fight = Mover.Combat.CombatEncounter.Fight;
            foreach (PlayerCharacter CrossedCreature in ListCrossedCreature)
            {
                if (CrossedCreature.CurrentHP > 0 && IsTooCloseTo(CrossedCreature, Point) && !SpaceSharing.CanShare(Fight, Mover, CrossedCreature))
                {
                    return true;
                }
            }

            foreach (SpellBarrier CrossedBarrier in ListCrossedBarrier)
            {
                Vector3 BarrierPoint = ChunkOrigin.Rebase(Point, CombatFrame.FrameOf(Mover), CrossedBarrier.Frame);
                bool IsThere = !IllusionExamination.IsDisbelieved(CrossedBarrier.SourceSpell, Mover);
                if (IsThere && CrossedBarrier.OverlapsSpace(BarrierPoint, PhysicsManager.CharacterRadius))
                {
                    return true;
                }
            }

            return false;
        }

        // A flyer above the creature isn't in its space.
        private bool IsTooCloseTo(PlayerCharacter Creature, Vector3 Point)
        {
            return Math.Abs(CombatFrame.PositionSeenBy(Mover, Creature).Z - Point.Z) < PhysicsManager.CharacterLength
                && OverworldEncounter.IsInSpaceOf(Mover, Point, Creature, WalkTolerance);
        }

        /// <summary>
        /// The move is over: a mover left inside goes back to where it last stood outside, the bodies push each other again, and the lasting spell that let it pass acts on
        /// the creature it passed through. True when it moved the mover.
        /// </summary>
        public bool Close(Skirmish Fight)
        {
            if (!IsOpen)
            {
                return false;
            }

            Follow();
            IsOpen = false;
            bool GoesBack = HasOutsidePosition && Holds(Mover.Position);
            if (GoesBack)
            {
                ChunkCross.Settle(Mover, OutsidePosition.X, OutsidePosition.Z, OutsidePosition.Y);
                Mover.Movement.SetPosition(Mover.Position);
            }

            if (Mover.Movement.PhysicsDriven && !AlliesMakeRoom)
            {
                ClosePassage();
            }

            if (HasPassed && CrossingSpell != null)
            {
                CrossingSpell.CrossedRound = Fight.Round;
                CrossingSpell.SourceCastableSpell.ApplyMoment(Fight, CrossingSpell, GetFirstCreature(), LifeSimRequirement.SpellSpaceCrossedRequirementName, false);
            }

            if (PassingSpell != null)
            {
                foreach (PlayerCharacter PassedCreature in ListEnteredCreature)
                {
                    PassingSpell.SourceCastableSpell.ApplyMoment(Fight, PassingSpell, PassedCreature, LifeSimRequirement.SpellSpaceCrossedRequirementName, false);
                }
            }

            if (ShoulderingSpell != null)
            {
                foreach (PlayerCharacter EnteredCreature in ListEnteredCreature)
                {
                    ShoulderingSpell.CrossedDegree = DicDegreeByCreature[EnteredCreature];
                    ShoulderingSpell.SourceCastableSpell.ApplyMoment(Fight, ShoulderingSpell, EnteredCreature, LifeSimRequirement.SpellSpaceCrossedRequirementName, false);
                }
            }

            if (IsTumbling)
            {
                foreach (PlayerCharacter PassedCreature in ListEnteredCreature)
                {
                    Mover.ActiveSpells.PlayPassingMoments(Fight, PassedCreature);
                }
            }

            return GoesBack;
        }

        // The creatures of the fight that don't stop the mover: small underlings, or anyone for a swarm.
        private static List<PlayerCharacter> GetUnderfootCreatures(PlayerCharacter Mover)
        {
            List<PlayerCharacter> ListUnderfootCreature = new List<PlayerCharacter>();
            if (Mover.Combat.CombatEncounter == null || Mover.Combat.IsUnderfoot)
            {
                return ListUnderfootCreature;
            }

            foreach (PlayerCharacter Combatant in Mover.Combat.CombatEncounter.Fight.Bodies)
            {
                bool IsPassed = Combatant.Combat.IsUnderfoot || (Combatant != Mover && Mover.Combat.SpaceSharing.GoesThroughEveryone());
                if (IsPassed && Combatant.CurrentHP > 0)
                {
                    ListUnderfootCreature.Add(Combatant);
                }
            }

            return ListUnderfootCreature;
        }

        // The enemies whose space is difficult terrain for the move the mover is making, as it tumbles through one of them. Empty for any other move.
        public static List<PlayerCharacter> GetHinderingCreatures(PlayerCharacter Mover)
        {
            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Mover);
            List<PlayerCharacter> ListHinderingCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter UnderfootCreature in GetUnderfootCreatures(Mover))
            {
                if (UnderfootCreature.Combat.IsUnderfoot && UnderfootCreature.Combat.Owner != Mover)
                {
                    ListHinderingCreature.Add(UnderfootCreature);
                }
            }

            if (Move == null || Move.Rules.Crossing != GrantedMoveRules.Crossings.OneEnemyByAcrobatics)
            {
                return ListHinderingCreature;
            }

            Skirmish Fight = Mover.Combat.CombatEncounter.Fight;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(Mover, Combatant))
                {
                    ListHinderingCreature.Add(Combatant);
                }
            }

            return ListHinderingCreature;
        }

        // The creatures under the flat line between the two points, which are in the map of the frame: those a leap goes over.
        public static List<PlayerCharacter> GetCreaturesLeaptOver(Skirmish Fight, PlayerCharacter Jumper, MapInfo Frame, Vector3 From, Vector3 To)
        {
            List<PlayerCharacter> ListCreature = new List<PlayerCharacter>();
            Vector2 Way = new Vector2(To.X - From.X, To.Y - From.Y);
            float LengthSquared = Way.LengthSquared();
            if (LengthSquared < 1f)
            {
                return ListCreature;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                Vector3 Place = CombatFrame.PositionIn(Combatant, Frame);
                Vector2 Offset = new Vector2(Place.X - From.X, Place.Y - From.Y);
                float Progress = Vector2.Dot(Offset, Way) / LengthSquared;
                bool IsUnder = Progress > 0f && Progress < 1f && (Offset - Way * Progress).Length() < Combatant.CreatureSize.GetSpaceRadiusUnits();
                if (Combatant != Jumper && Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(Jumper, Combatant) && IsUnder)
                {
                    ListCreature.Add(Combatant);
                }
            }

            return ListCreature;
        }
    }
}
