using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.Core.Characters.Character;
using ProjectEternity.Core.Graphics.Importing;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{

    public sealed class CharacterNavigation
    {
        private readonly PlayerCharacter Character;

        internal CharacterNavigation(PlayerCharacter Character)
        {
            this.Character = Character;

        }

        // Plans a local path, running when the caller is hurried or the character's situation calls for running.
        public FollowPath PlanPath(MapInfo Chunk, Vector3 Goal, bool Hurried)
        {
            return PlanPathWithGait(Chunk, Goal, Hurried || PrefersRunning());
        }

        // Plans the path of a move that can pass through what the crossing holds, as the space of an enemy, instead of going around it.
        public FollowPath PlanPath(MapInfo Chunk, Vector3 Goal, bool Hurried, SpaceCrossing Crossing)
        {
            return PlanPathWithGait(Chunk, Goal, Hurried || PrefersRunning(), Crossing);
        }

        // True when the objective the character pursues is urgent or one of its personalities prefers running.
        public bool PrefersRunning()
        {
            AIObjective Top = Character.Orders.TopObjective();
            if (Top != null && Top.Urgency > 0)
            {
                return true;
            }

            foreach (Personality ActivePersonality in Character.AI.ListPersonality)
            {
                if (ActivePersonality.PrefersRun)
                {
                    return true;
                }
            }

            return false;
        }

        // Plans a local path at the gait the caller chose.
        public FollowPath PlanPathWithGait(MapInfo Chunk, Vector3 Goal, bool Running)
        {
            if (Character.Combat.CombatEncounter == null)
            {
                List<PathSegment> ListDungeonWay = WorldStream.DungeonPlaces.GetWay(Character, Chunk, Goal);
                if (ListDungeonWay.Count > 0)
                {
                    GroundGait.Apply(ListDungeonWay, Running, Character.Movement.Body);
                    return new FollowPath(Character, ListDungeonWay, Character.SharedMapContex.CurrentMapInfo);
                }
            }

            return PlanPathWithGait(Chunk, Goal, Running, new SpaceCrossing(Character));
        }

        private FollowPath PlanPathWithGait(MapInfo Chunk, Vector3 Goal, bool Running, SpaceCrossing Crossing)
        {
            RouteStyle Style = RouteStyle.Direct;
            bool PreferLinks = false;
            AIObjective Top = Character.Orders.TopObjective();
            foreach (Personality ActivePersonality in Character.AI.ListPersonality)
            {
                if (ActivePersonality.PrefersOptionalLinks)
                {
                    PreferLinks = true;
                }

                if (Top != null && Top.IsFight && ActivePersonality.HasCombatTaste)
                {
                    Style = Personality.RouteFor(ActivePersonality.Taste);
                }
            }

            List<PathSegment> ListSegments = new List<PathSegment>();
            if (Chunk != null)
            {
                List<NavCut> ListCuts = new List<NavCut>();
                List<NavOffMeshLink> ListLinks = new List<NavOffMeshLink>();
                List<NavTriangle> ListSurfaces = new List<NavTriangle>();
                GatherLocalChanges(ListCuts, ListLinks);
                CutOutSpellBarriers(Chunk, ListCuts, Crossing);
                AddLaidSpellBarriers(Chunk, ListCuts, ListSurfaces);
                List<PlayerCharacter> ListOtherCombatant = GetOtherCombatants(Crossing);
                bool HasRoom = false;
                if (Character.Combat.CombatEncounter != null && Character.Combat.CombatEncounter.RealTime && PathWorld.HasLand(Chunk))
                {
                    ListSegments = FindPathAroundZones(Chunk, Goal, Style, PreferLinks, ListCuts, ListLinks, ListSurfaces);
                    HasRoom = StepAside(Chunk, ListSegments, ListOtherCombatant);
                }

                if (!HasRoom)
                {
                    CutOut(Chunk, ListOtherCombatant, ListCuts);
                    ListSegments = FindPathAroundZones(Chunk, Goal, Style, PreferLinks, ListCuts, ListLinks, ListSurfaces);
                }
            }

            GroundGait.Apply(ListSegments, Running, Character.Movement.Body);
            return new FollowPath(Character, ListSegments);
        }

        // Around the zones that keep the character out too. Without a way around them, as to a creature that stands in one, the path goes as far as their edge, where its budget ends it
        // (StrideBudget).
        private List<PathSegment> FindPathAroundZones(MapInfo Chunk, Vector3 Goal, RouteStyle Style, bool PreferLinks, List<NavCut> ListOpenCut, List<NavOffMeshLink> ListLinks,
            List<NavTriangle> ListSurfaces)
        {
            List<NavCut> ListCuts = new List<NavCut>(ListOpenCut);
            CutOutBarringZones(Chunk, ListCuts);
            List<PathSegment> ListSegments = FindLocalPath(Chunk, Goal, Style, PreferLinks, ListCuts, ListLinks, ListSurfaces);
            if (ListSegments.Count == 0)
            {
                ListSegments = FindDungeonPath(Chunk, Goal, Style, PreferLinks, ListCuts, ListLinks, ListSurfaces);
            }

            if (ListSegments.Count == 0 && ListCuts.Count > ListOpenCut.Count)
            {
                ListSegments = FindLocalPath(Chunk, Goal, Style, PreferLinks, ListOpenCut, ListLinks, ListSurfaces);
            }

            return ListSegments;
        }

        private List<PathSegment> FindLocalPath(MapInfo Chunk, Vector3 Goal, RouteStyle Style, bool PreferLinks, List<NavCut> ListCuts, List<NavOffMeshLink> ListLinks, List<NavTriangle> ListSurfaces)
        {
            return LocalPathQuery.Find(Chunk, Character.Position, Goal, Character.Movement.Body, Style, PreferLinks, ListCuts, ListLinks, null, RoadTravel.Preference(Character),
                null, ListSurfaces);
        }

        // The way of a combatant around the walls of a dungeon, which goes further aside than the local search looks. The search finds its first stretch, as long as a move,
        // around the other combatants, and the way of the dungeon goes on from there. Empty anywhere else, or when the others leave no room to pass.
        private List<PathSegment> FindDungeonPath(MapInfo Chunk, Vector3 Goal, RouteStyle Style, bool PreferLinks, List<NavCut> ListCuts, List<NavOffMeshLink> ListLinks, List<NavTriangle> ListSurfaces)
        {
            List<PathSegment> ListWay = WorldStream.DungeonPlaces.GetWay(Character, Chunk, Goal);
            if (ListWay.Count == 0)
            {
                return ListWay;
            }

            for (float Length = PracticeMath.StrideUnits(Character) + DungeonKit.CellSize; Length > NavMeshLimits.AgentRadius; Length *= 0.5f)
            {
                PathSegment Rest = DungeonRoute.GetRest(ListWay[0], Length);
                List<PathSegment> ListStretch = FindLocalPath(Chunk, Rest.Polyline[0], Style, PreferLinks, ListCuts, ListLinks, ListSurfaces);
                if (ListStretch.Count > 0)
                {
                    ListStretch.Add(Rest);
                    return ListStretch;
                }
            }

            return new List<PathSegment>();
        }

        public FollowPath PlanPath(LifeSimMap Map, Vector3 Goal, bool Hurried)
        {
            if (Map == null)
            {
                return PlanPath((MapInfo)null, Goal, Hurried);
            }

            if (Map.Chunk != null && (Map.Chunk.Heights != null || Map.Chunk.Kind == GroundKind.Grid))
            {
                return PlanPath(Map.Chunk, Goal, Hurried);
            }

            return PlanPath(Map.StandaloneInfo, Goal, Hurried);
        }

        public ChunkHop NextHop()
        {
            AIObjective Top = Character.Orders.TopObjective();
            if (Top == null)
            {
                return null;
            }

            foreach (AutomatedAction ActiveStep in Top.ListRemainingStep)
            {
                if (ActiveStep is CrossPortalAction Portal)
                {
                    return Portal.Hop;
                }

                if (ActiveStep is BorderCrossAction Border)
                {
                    return Border.Hop;
                }
            }

            return null;
        }

        public void AccountForWhatWasSeen()
        {
            AIObjective Top = Character.Orders.TopObjective();
            if (Top == null || Top.ChosenBehavior == null)
            {
                return;
            }

            ChunkHop Next = NextHop();
            if (Next != null && Character.AI.Belief.RouteLink(Next.FromChunk, Next.ToChunk) == null)
            {
                Character.Orders.RefillSteps(Top);
                if (Top.ListRemainingStep.Count == 0)
                {
                    WaitAction Pause = new WaitAction(Character, 1);
                    Top.ListRemainingStep.Add(Pause);
                    Character.Orders.ListCurrentAIObjectiveStep = Top.ListRemainingStep;
                    Pause.OnStarted();
                }

                return;
            }

            if (Top.ListRemainingStep.Count == 0 || Top.ListRemainingStep[0] is WaitAction)
            {
                return;
            }

            FollowPath Path = Top.ListRemainingStep[0] as FollowPath;
            if (Path == null || Path.Segments.Count == 0 || Path.SegmentIndex >= Path.Segments.Count)
            {
                return;
            }

            PathSegment Segment = Path.Segments[Path.SegmentIndex];
            if (Segment.Polyline.Count == 0)
            {
                return;
            }

            Vector3 Ahead = Segment.Polyline[Segment.Polyline.Count - 1];
            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            foreach (BelievedObject BelievedBlocker in Character.AI.Belief.ListObject)
            {
                if (BelievedBlocker.Kind != WorldMarkerKind.Blocker || BelievedBlocker.Chunk != Here)
                {
                    continue;
                }

                if (Vector3.Distance(Ahead, BelievedBlocker.LocalPosition) <= 12f)
                {
                    Top.ListRemainingStep.Insert(0, new WaitAction(Character, 1));
                    Character.Orders.ListCurrentAIObjectiveStep = Top.ListRemainingStep;
                    return;
                }
            }

            if (ObstacleOnPath(Path) == null)
            {
                return;
            }

            Character.Orders.RefillSteps(Top);
            FollowPath Replanned;
            if (Top.ListRemainingStep.Count > 0)
            {
                Replanned = Top.ListRemainingStep[0] as FollowPath;
            }
            else
            {
                Replanned = null;
            }
            if (Replanned != null && Replanned.Segments.Count > 0 && ObstacleOnPath(Replanned) == null)
            {
                return;
            }

            if (Top.ListRemainingStep.Count > 0 && Top.ListRemainingStep[0] is WaitAction)
            {
                return;
            }

            WaitAction ObstaclePause = new WaitAction(Character, 1);
            Top.ListRemainingStep.Insert(0, ObstaclePause);
            Character.Orders.ListCurrentAIObjectiveStep = Top.ListRemainingStep;
            ObstaclePause.OnStarted();
        }

        void GatherLocalChanges(List<NavCut> Cuts, List<NavOffMeshLink> Links)
        {
            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            if (Here == null || Character.AI.Belief == null || Character.Movement.Body == null)
            {
                return;
            }

            foreach (BelievedObject NavigationBelief in Character.AI.Belief.ListObject)
            {
                if (NavigationBelief.Chunk != Here)
                {
                    continue;
                }

                if (NavigationBelief.Kind == WorldMarkerKind.Obstacle)
                {
                    NavCut Cut = new NavCut();
                    Cut.Center = NavigationBelief.LocalPosition;
                    if (NavigationBelief.CutRadius > 0f)
                    {
                        Cut.Radius = NavigationBelief.CutRadius;
                    }
                    else
                    {
                        Cut.Radius = NavCut.DefaultRadius;
                    }
                    Cuts.Add(Cut);
                }

                if (NavigationBelief.HasTraversal && Character.Movement.Body.Allows(NavigationBelief.TraversalKind))
                {
                    Links.Add(new NavOffMeshLink(NavigationBelief.TraversalKind, NavigationBelief.LocalPosition, NavigationBelief.TraversalEnd));
                }
            }
        }

        // In an encounter the other standing combatants hold their spaces, so a path goes around them instead of through them, whichever chunk they stand in.
        // One the move can pass through leaves the way open.
        List<PlayerCharacter> GetOtherCombatants(SpaceCrossing Crossing)
        {
            List<PlayerCharacter> ListOtherCombatant = new List<PlayerCharacter>();
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return ListOtherCombatant;
            }

            foreach (PlayerCharacter OtherCombatant in Encounter.Fight.Bodies)
            {
                if (OtherCombatant == Character || OtherCombatant.CurrentHP <= 0 || Crossing.PassesThrough(OtherCombatant))
                {
                    continue;
                }

                ListOtherCombatant.Add(OtherCombatant);
            }

            return ListOtherCombatant;
        }

        // False when there is no room next to one of them.
        bool StepAside(MapInfo Chunk, List<PathSegment> ListSegments, List<PlayerCharacter> ListOtherCombatant)
        {
            foreach (PlayerCharacter OtherCombatant in ListOtherCombatant)
            {
                if (!BodyDetour.StepAside(Chunk, ListSegments, Character, OtherCombatant))
                {
                    return false;
                }
            }

            return true;
        }

        static void CutOut(MapInfo Chunk, List<PlayerCharacter> ListOtherCombatant, List<NavCut> ListCuts)
        {
            foreach (PlayerCharacter OtherCombatant in ListOtherCombatant)
            {
                NavCut Cut = new NavCut();
                Cut.Center = CombatFrame.PositionIn(OtherCombatant, Chunk);
                Cut.Radius = NavCut.DefaultRadius;
                ListCuts.Add(Cut);
            }
        }

        // The standing upright sections of the barriers that stop creatures in the character's fight, as a wall of stone: the path goes around them.
        // A flat section, as a bridge, is walked on instead.
        void CutOutSpellBarriers(MapInfo Chunk, List<NavCut> ListCuts, SpaceCrossing Crossing)
        {
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return;
            }

            foreach (SpellBarrier StandingBarrier in Encounter.Fight.GetSpellBarriers())
            {
                if (!StandingBarrier.Form.BlocksMovement || Crossing.PassesThrough(StandingBarrier))
                {
                    continue;
                }

                foreach (BarrierSection Section in StandingBarrier.ListSection)
                {
                    if (Section.IsDestroyed || Section.Orientation == BarrierSection.Orientations.Flat)
                    {
                        continue;
                    }

                    // A path keeps a character's width from the wall, as from any creature.
                    float CutRadius = Section.ThicknessUnits * .5f + NavCut.DefaultRadius;
                    Vector3 Start = ChunkOrigin.Rebase(Section.Start, StandingBarrier.Frame, Chunk);
                    Vector3 End = ChunkOrigin.Rebase(Section.End, StandingBarrier.Frame, Chunk);
                    int CutCount = (int)Math.Ceiling(Vector3.Distance(Start, End) / CutRadius) + 1;
                    for (int C = 0; C < CutCount; C++)
                    {
                        NavCut Cut = new NavCut();
                        Cut.Center = Vector3.Lerp(Start, End, (float)C / (CutCount - 1));
                        Cut.Radius = CutRadius;
                        ListCuts.Add(Cut);
                    }
                }
            }
        }

        // The areas of the zones that keep the character out, as hazards it believes in: the path goes around them. The one it stands in stays open, for it to leave.
        void CutOutBarringZones(MapInfo Chunk, List<NavCut> ListCuts)
        {
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return;
            }

            foreach (SpellZone ActiveZone in Encounter.Fight.GetSpellZones())
            {
                if (!ActiveZone.Bars(Character) || !ActiveZone.CoversWholeArea())
                {
                    continue;
                }

                foreach (SpellDamageArea BarredPiece in ActiveZone.GetArea(Chunk).GetPieces())
                {
                    if (BarredPiece.Contains(Character.Position))
                    {
                        continue;
                    }

                    // A little wider than the area, so a path along its edge never cuts through a corner of it.
                    NavCut Cut = new NavCut();
                    Cut.BarredArea = BarredPiece.CreateWithSize(BarredPiece.Size + NavMeshLimits.AgentRadius);
                    ListCuts.Add(Cut);
                }
            }
        }

        // The ground of the barriers laid flat in the character's fight, as a bridge of stone between two roofs or stairs: the path can walk on them, and not on
        // the ground under them where no creature stands.
        void AddLaidSpellBarriers(MapInfo Chunk, List<NavCut> ListCuts, List<NavTriangle> ListSurfaces)
        {
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return;
            }

            foreach (SpellBarrier StandingBarrier in Encounter.Fight.GetSpellBarriers())
            {
                PlayerCharacter BarrierUser = StandingBarrier.SourceSpell.SpellUser;
                if (StandingBarrier.Form.CarriesOnlyAllies && Character != BarrierUser && !Encounter.Fight.Relations.IsAllied(BarrierUser, Character))
                {
                    continue;
                }

                foreach (NavTriangle Surface in StandingBarrier.GetWalkSurfaces())
                {
                    ListSurfaces.Add(new NavTriangle(ChunkOrigin.Rebase(Surface.A, StandingBarrier.Frame, Chunk), ChunkOrigin.Rebase(Surface.B, StandingBarrier.Frame, Chunk),
                        ChunkOrigin.Rebase(Surface.C, StandingBarrier.Frame, Chunk), Surface.Area));
                }

                foreach (BoxVolume Step in StandingBarrier.GetWalkSteps())
                {
                    NavCut Cut = new NavCut();
                    Cut.IsUnderCeiling = true;
                    Cut.Ceiling = Step;
                    Cut.Ceiling.Position = ChunkOrigin.Rebase(Step.Position, StandingBarrier.Frame, Chunk);
                    ListCuts.Add(Cut);
                }
            }
        }

        BelievedObject ObstacleOnPath(FollowPath Path)
        {
            for (int S = Path.SegmentIndex; S < Path.Segments.Count; S++)
            {
                BelievedObject Hit = ObstacleOnRoute(Path.Segments[S]);
                if (Hit != null)
                {
                    return Hit;
                }
            }

            return null;
        }

        BelievedObject ObstacleOnRoute(PathSegment Segment)
        {
            if (Segment == null || Segment.Polyline.Count < 2)
            {
                return null;
            }

            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            foreach (BelievedObject BelievedObstacle in Character.AI.Belief.ListObject)
            {
                if (BelievedObstacle.Kind != WorldMarkerKind.Obstacle || BelievedObstacle.Chunk != Here)
                {
                    continue;
                }

                if (RouteCrosses(Segment, BelievedObstacle))
                {
                    return BelievedObstacle;
                }
            }

            return null;
        }

        static bool RouteCrosses(PathSegment Segment, BelievedObject Obstacle)
        {
            float Radius;
            if (Obstacle.CutRadius > 0f)
            {
                Radius = Obstacle.CutRadius;
            }
            else
            {
                Radius = NavCut.DefaultRadius;
            }
            float RadiusSq = Radius * Radius;
            int Last = Segment.Polyline.Count - 1;
            for (int P = 0; P < Last; P++)
            {
                if (SamplesHit(Segment.Polyline[P], Segment.Polyline[P + 1], Obstacle.LocalPosition, RadiusSq))
                {
                    return true;
                }
            }

            return false;
        }

        static bool SamplesHit(Vector3 From, Vector3 To, Vector3 Center, float RadiusSq)
        {
            Vector3 Flat = new Vector3(To.X - From.X, To.Y - From.Y, 0f);
            int Steps = (int)(Flat.Length() / 8f);
            if (Steps < 1)
            {
                Steps = 1;
            }

            for (int S = 0; S < Steps; S++)
            {
                float T = S / (float)Steps;
                float DX = From.X + (To.X - From.X) * T - Center.X;
                float DY = From.Y + (To.Y - From.Y) * T - Center.Y;
                if (DX * DX + DY * DY <= RadiusSq)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
