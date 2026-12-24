using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The trail a creature leaves on the ground as it moves of its own will, 5 feet wide: the spaces it leaves become the zone of the spell, as shifting rubble
    // or flames. The space it stands in isn't part of it yet.
    public sealed class SpellZoneTrail
    {
        public const float WidthFeet = 5f;
        // How far behind the creature the trail starts: half its space, and half the space it left.
        private const float SpaceFeet = 5f;
        // How far the creature moves before the trail keeps another point.
        private const float PointSpacingFeet = 1f;

        private readonly PlayerCharacter Walker;
        // The rounds of the spell the creature leaves the trail for. 0 for one left only during its first Stride.
        private readonly int TrailRounds;
        private readonly int InitialRounds;
        // How many turns of the spell user each part of the trail stays. 0 for as long as the spell.
        private readonly int StretchRounds;
        // The creature leaves the trail during the moves that are part of the spell only.
        private readonly bool FollowsSpellMovesOnly;
        // The height of the trail and whether it conceals the creatures on one side of it from those on the other.
        public readonly int HeightFeet;
        public readonly bool ConcealsAcross;
        public readonly List<SpellTrailStretch> ListStretch;
        // The move action the stretch in progress belongs to. -1 before the first.
        private int TrailedMoveAction = -1;
        private bool IsFirstStrideOver;

        public SpellZoneTrail(PlayerCharacter Walker, int TrailRounds, int InitialRounds, int StretchRounds, bool FollowsSpellMovesOnly, int HeightFeet, bool ConcealsAcross)
        {
            this.Walker = Walker;
            this.TrailRounds = TrailRounds;
            this.InitialRounds = InitialRounds;
            this.StretchRounds = StretchRounds;
            this.FollowsSpellMovesOnly = FollowsSpellMovesOnly;
            this.HeightFeet = HeightFeet;
            this.ConcealsAcross = ConcealsAcross;
            ListStretch = new List<SpellTrailStretch>();
        }

        // True while the creature moves of its own will on the ground, in an encounter.
        private bool IsWalking()
        {
            OverworldEncounter Encounter = Walker.Combat.CombatEncounter;
            return Encounter != null && Encounter.IsMoving(Walker) && Walker.Movement.IsGroundedForCombat() && !OverworldEncounter.IsHoldingFlight(Walker);
        }

        private bool IsMadeBySpell(string SpellName)
        {
            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Walker);
            return Move != null && Move.SourceName == SpellName;
        }

        // The parts of the trail that stayed long enough are gone.
        private void FadeStretches(int RoundsLeft)
        {
            for (int S = ListStretch.Count - 1; S >= 0; S--)
            {
                if (StretchRounds > 0 && ListStretch[S].SpellRoundsLeft - RoundsLeft >= StretchRounds)
                {
                    ListStretch.RemoveAt(S);
                }
            }
        }

        // Follows the creature from point to point while it walks. SourceSpell: the spell whose zone the trail is.
        public void Follow(ActiveSpell SourceSpell)
        {
            int RoundsLeft = SourceSpell.RoundsLeft;
            FadeStretches(RoundsLeft);
            bool Walks = IsWalking() && (!FollowsSpellMovesOnly || IsMadeBySpell(SourceSpell.CastSpell.Name));
            if (!Walks || IsFirstStrideOver || (TrailRounds > 0 && InitialRounds - RoundsLeft >= TrailRounds))
            {
                IsFirstStrideOver |= TrailRounds == 0 && TrailedMoveAction >= 0 && !Walks;
                return;
            }

            MapInfo Frame = CombatFrame.FrameOf(Walker);
            if (ListStretch.Count == 0 || TrailedMoveAction != Walker.Combat.MoveActionsStarted)
            {
                TrailedMoveAction = Walker.Combat.MoveActionsStarted;
                ListStretch.Add(new SpellTrailStretch(Frame, Walker.Position, RoundsLeft));
                return;
            }

            SpellTrailStretch CurrentStretch = ListStretch[ListStretch.Count - 1];
            Vector3 Position = CombatFrame.PositionIn(Walker, CurrentStretch.Frame);
            if (Vector3.Distance(CurrentStretch.ListPoint[CurrentStretch.ListPoint.Count - 1], Position) >= PracticeMath.ToUnits(PointSpacingFeet))
            {
                CurrentStretch.ListPoint.Add(Position);
            }
        }

        // The creature stands in the space the trail ends at: the part of the stretch it left behind it. Empty while it left no space yet.
        public List<Vector3> GetLeftPoints(SpellTrailStretch Stretch)
        {
            List<Vector3> ListLeftPoint = new List<Vector3>();
            float Skipped = 0f;
            float SpaceUnits = PracticeMath.ToUnits(SpaceFeet);
            Vector3 Ahead = Stretch.ListPoint[Stretch.ListPoint.Count - 1];
            for (int P = Stretch.ListPoint.Count - 2; P >= 0; P--)
            {
                Vector3 LeftPoint = Stretch.ListPoint[P];
                float Length = Vector3.Distance(Ahead, LeftPoint);
                if (ListLeftPoint.Count == 0 && Skipped + Length >= SpaceUnits - .01f)
                {
                    ListLeftPoint.Add(Vector3.Lerp(Ahead, LeftPoint, MathHelper.Clamp((SpaceUnits - Skipped) / Math.Max(Length, .001f), 0f, 1f)));
                }

                if (ListLeftPoint.Count > 0)
                {
                    ListLeftPoint.Add(LeftPoint);
                }

                Skipped += Length;
                Ahead = LeftPoint;
            }

            return ListLeftPoint;
        }

        public bool Contains(Vector3 Position, MapInfo Frame)
        {
            foreach (SpellTrailStretch LaidStretch in ListStretch)
            {
                Vector3 StretchPosition = ChunkOrigin.Rebase(Position, Frame, LaidStretch.Frame);
                List<Vector3> ListLeftPoint = GetLeftPoints(LaidStretch);
                for (int P = 1; P < ListLeftPoint.Count; P++)
                {
                    if (IsBeside(StretchPosition, ListLeftPoint[P - 1], ListLeftPoint[P]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool IsBeside(Vector3 Position, Vector3 Start, Vector3 End)
        {
            Vector3 Way = End - Start;
            float Progress = 0f;
            if (Way.LengthSquared() > .0001f)
            {
                Progress = MathHelper.Clamp(Vector3.Dot(Position - Start, Way) / Way.LengthSquared(), 0f, 1f);
            }

            Vector3 Offset = Position - (Start + Way * Progress);
            return new Vector2(Offset.X, Offset.Y).Length() <= PracticeMath.ToUnits(WidthFeet) * .5f && Math.Abs(Offset.Z) <= PracticeMath.ToUnits(HeightFeet);
        }

        // True when the trail conceals the two points from each other: the line between them crosses it no higher than it stands.
        public bool ConcealsBetween(Vector3 From, MapInfo FromFrame, Vector3 To, MapInfo ToFrame)
        {
            if (!ConcealsAcross)
            {
                return false;
            }

            foreach (SpellTrailStretch LaidStretch in ListStretch)
            {
                Vector3 StretchFrom = ChunkOrigin.Rebase(From, FromFrame, LaidStretch.Frame);
                Vector3 StretchTo = ChunkOrigin.Rebase(To, ToFrame, LaidStretch.Frame);
                List<Vector3> ListLeftPoint = GetLeftPoints(LaidStretch);
                for (int P = 1; P < ListLeftPoint.Count; P++)
                {
                    if (IsCrossed(StretchFrom, StretchTo, ListLeftPoint[P - 1], ListLeftPoint[P]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool IsCrossed(Vector3 From, Vector3 To, Vector3 Start, Vector3 End)
        {
            Vector2 Line = new Vector2(To.X - From.X, To.Y - From.Y);
            Vector2 Way = new Vector2(End.X - Start.X, End.Y - Start.Y);
            Vector2 Between = new Vector2(Start.X - From.X, Start.Y - From.Y);
            float Cross = Line.X * Way.Y - Line.Y * Way.X;
            if (Math.Abs(Cross) < .0001f)
            {
                return false;
            }

            float AlongLine = (Between.X * Way.Y - Between.Y * Way.X) / Cross;
            float AlongWay = (Between.X * Line.Y - Between.Y * Line.X) / Cross;
            if (AlongLine < 0f || AlongLine > 1f || AlongWay < 0f || AlongWay > 1f)
            {
                return false;
            }

            float Height = MathHelper.Lerp(From.Z, To.Z, AlongLine) - MathHelper.Lerp(Start.Z, End.Z, AlongWay);
            return Height <= PracticeMath.ToUnits(HeightFeet);
        }
    }
}
