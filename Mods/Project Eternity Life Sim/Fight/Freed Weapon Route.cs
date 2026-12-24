using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The way a released weapon flies to its target: straight when nothing stands between them, or else over the ground around what does. It stops as soon as the target is
    // within its reach.
    public sealed class FreedWeaponRoute
    {
        // How far within its reach it stops.
        private const float ReachMargin = 1f;

        private readonly OverworldEncounter Encounter;
        private readonly FreedWeapon FlyingWeapon;
        private readonly PlayerCharacter Target;
        // Where the target stands, in the frame of the chunk of the weapon.
        private readonly Vector3 TargetPosition;
        private readonly float ReachUnits;

        public FreedWeaponRoute(OverworldEncounter Encounter, FreedWeapon FlyingWeapon, PlayerCharacter Striker, PlayerCharacter Target)
        {
            this.Encounter = Encounter;
            this.FlyingWeapon = FlyingWeapon;
            this.Target = Target;
            TargetPosition = CombatFrame.PositionIn(Target, FlyingWeapon.Frame);
            ReachUnits = OverworldEncounter.GetMeleeReachUnits(Striker, Target, FlyingWeapon.Weapon) - ReachMargin;
        }

        public bool IsWithinReach()
        {
            return IsWithinReachFrom(FlyingWeapon.Position);
        }

        // The points the weapon flies through, its own place first, no farther than this many feet. Only its own place when it can't get closer.
        public List<Vector3> GetFlight(float Feet)
        {
            List<Vector3> ListWayPoint = new List<Vector3>();
            if (IsWayClear(FlyingWeapon.Position, TargetPosition) && !CrossesEnemySpace(FlyingWeapon.Position, TargetPosition))
            {
                ListWayPoint.Add(TargetPosition);
            }
            else
            {
                List<PathSegment> ListSegment = LocalPathQuery.Find(FlyingWeapon.Frame, FlyingWeapon.Position, TargetPosition, new TraversalCapabilities(), RouteStyle.Direct, false,
                    GetCuts(), null, null, null, null, ChunkCross.Maps);
                foreach (PathSegment WaySegment in ListSegment)
                {
                    ListWayPoint.AddRange(WaySegment.Polyline);
                }
            }

            return GetFlownPoints(ListWayPoint, PracticeMath.ToUnits(Feet));
        }

        private List<Vector3> GetFlownPoints(List<Vector3> ListWayPoint, float UnitsLeft)
        {
            float StepUnits = PracticeMath.ToUnits(1f);
            Vector3 Place = FlyingWeapon.Position;
            List<Vector3> ListFlownPoint = new List<Vector3>();
            ListFlownPoint.Add(Place);
            foreach (Vector3 WayPoint in ListWayPoint)
            {
                float PointDistance = Vector3.Distance(Place, WayPoint);
                while (PointDistance > 0f && UnitsLeft > 0f && !IsWithinReachFrom(Place))
                {
                    float FlownUnits = Math.Min(StepUnits, Math.Min(PointDistance, UnitsLeft));
                    Place = Vector3.Lerp(Place, WayPoint, FlownUnits / PointDistance);
                    PointDistance -= FlownUnits;
                    UnitsLeft -= FlownUnits;
                }

                if (Place != ListFlownPoint[ListFlownPoint.Count - 1])
                {
                    ListFlownPoint.Add(Place);
                }
            }

            return ListFlownPoint;
        }

        private bool IsWithinReachFrom(Vector3 Place)
        {
            return Vector3.Distance(Place, TargetPosition) <= ReachUnits && IsWayClear(Place, TargetPosition);
        }

        // True when no solid and no barrier stands between the two points.
        private bool IsWayClear(Vector3 From, Vector3 To)
        {
            foreach (SpellBarrier StandingBarrier in Encounter.Fight.GetSpellBarriers())
            {
                if (StopsWeapon(StandingBarrier) && StandingBarrier.GetCrossedSection(GetBarrierPoint(StandingBarrier, From), GetBarrierPoint(StandingBarrier, To)) != null)
                {
                    return false;
                }
            }

            Vector3 Way = To - From;
            float Distance = Way.Length();
            if (Distance <= ReachMargin)
            {
                return true;
            }

            Vector3 Start = ChunkOrigin.ModelWorld(From + SpellBarrier.LineRise, ChunkOrigin.Shift(FlyingWeapon.Frame));
            Ray WayRay = new Ray(Start, new Vector3(Way.X, Way.Z, Way.Y) / Distance);
            List<MapInfo> ListChunk = ChunkCross.ChunksNear(FlyingWeapon.Frame, From, Distance);
            return !TraversalSurfaces.Pick(ListChunk, WayRay, Distance, false, out ChunkSurfaceHit Obstacle);
        }

        private Vector3 GetBarrierPoint(SpellBarrier StandingBarrier, Vector3 Point)
        {
            return StandingBarrier.ToBarrierFrame(Point + SpellBarrier.LineRise, FlyingWeapon.Frame);
        }

        // A barrier that holds back flyers, as a wall of wind, stops it as a solid one does.
        private static bool StopsWeapon(SpellBarrier StandingBarrier)
        {
            return StandingBarrier.Form.BlocksMovement || StandingBarrier.Form.FlyerSave.Length > 0;
        }

        private bool CrossesEnemySpace(Vector3 From, Vector3 To)
        {
            Vector3 Way = To - From;
            float WayLength = Way.Length();
            if (WayLength <= ReachMargin)
            {
                return false;
            }

            foreach (PlayerCharacter Enemy in GetOtherEnemies())
            {
                Vector3 EnemyPosition = CombatFrame.PositionIn(Enemy, FlyingWeapon.Frame);
                float Along = MathHelper.Clamp(Vector3.Dot(EnemyPosition - From, Way) / WayLength, 0f, WayLength);
                if (Vector3.Distance(From + Way * (Along / WayLength), EnemyPosition) < Enemy.CreatureSize.GetSpaceRadiusUnits())
                {
                    return true;
                }
            }

            return false;
        }

        // The standing enemies other than the target, whose spaces the weapon flies around.
        private List<PlayerCharacter> GetOtherEnemies()
        {
            List<PlayerCharacter> ListEnemy = new List<PlayerCharacter>();
            foreach (PlayerCharacter Body in Encounter.Fight.Bodies)
            {
                if (Body != Target && Encounter.Fight.Relations.IsHostile(FlyingWeapon.Wielder, Body))
                {
                    ListEnemy.Add(Body);
                }
            }

            return ListEnemy;
        }

        // What the way over the ground goes around: the spaces of the other enemies and the standing sections of the barriers.
        private List<NavCut> GetCuts()
        {
            List<NavCut> ListCut = new List<NavCut>();
            foreach (PlayerCharacter Enemy in GetOtherEnemies())
            {
                AddCut(ListCut, CombatFrame.PositionIn(Enemy, FlyingWeapon.Frame), Math.Max(NavCut.DefaultRadius, Enemy.CreatureSize.GetSpaceRadiusUnits()));
            }

            foreach (SpellBarrier StandingBarrier in Encounter.Fight.GetSpellBarriers())
            {
                if (!StopsWeapon(StandingBarrier))
                {
                    continue;
                }

                foreach (BarrierSection Section in StandingBarrier.ListSection)
                {
                    if (!Section.IsDestroyed && Section.Orientation != BarrierSection.Orientations.Flat)
                    {
                        AddSectionCuts(ListCut, StandingBarrier, Section);
                    }
                }
            }

            return ListCut;
        }

        private void AddSectionCuts(List<NavCut> ListCut, SpellBarrier StandingBarrier, BarrierSection Section)
        {
            float CutRadius = Section.ThicknessUnits * .5f + NavCut.DefaultRadius;
            Vector3 Start = ChunkOrigin.Rebase(Section.Start, StandingBarrier.Frame, FlyingWeapon.Frame);
            Vector3 End = ChunkOrigin.Rebase(Section.End, StandingBarrier.Frame, FlyingWeapon.Frame);
            int GapCount = Math.Max(1, Convert.ToInt32(Math.Ceiling(Vector3.Distance(Start, End) / CutRadius)));
            for (int C = 0; C <= GapCount; C++)
            {
                AddCut(ListCut, Vector3.Lerp(Start, End, C / Convert.ToSingle(GapCount)), CutRadius);
            }
        }

        private static void AddCut(List<NavCut> ListCut, Vector3 Center, float Radius)
        {
            NavCut Cut = new NavCut();
            Cut.Center = Center;
            Cut.Radius = Radius;
            ListCut.Add(Cut);
        }
    }
}
