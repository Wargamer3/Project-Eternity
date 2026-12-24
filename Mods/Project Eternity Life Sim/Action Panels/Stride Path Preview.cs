using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The walk of a Stride to the pointed destination, laid on the ground while its player chooses, and how far it goes beside the mouse. Planned again when the
    /// destination or the character moves.
    /// </summary>
    public sealed class StridePathPreview
    {
        private readonly NavMapGameManager MapManager;
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Character;
        private readonly bool UsesGrantedStride;
        // The walk a click starts, in the frame of the character's chunk.
        private readonly List<Vector3> ListPathPoint;
        private Vector3 PlannedDestination;
        private Vector3 PlannedStart;
        private float PathUnits;
        private float ReachUnits;

        public bool HasPlannedPath { get; private set; }

        public StridePathPreview(NavMapGameManager MapManager, OverworldEncounter Encounter, PlayerCharacter Character, bool UsesGrantedStride)
        {
            this.MapManager = MapManager;
            this.Encounter = Encounter;
            this.Character = Character;
            this.UsesGrantedStride = UsesGrantedStride;
            ListPathPoint = new List<Vector3>();
        }

        public void Clear()
        {
            HasPlannedPath = false;
        }

        // Plans the walk to the destination when it changed, then lays it on the ground: blue as far as the Stride goes, orange past it.
        public void Show(Vector3 Destination)
        {
            if (!HasPlannedPath || Vector3.DistanceSquared(Destination, PlannedDestination) > 1f || Vector3.DistanceSquared(Character.Position, PlannedStart) > 1f)
            {
                ReachUnits = Encounter.PlanStridePreview(Character, Destination, UsesGrantedStride, ListPathPoint);
                PathUnits = 0f;
                for (int P = 1; P < ListPathPoint.Count; P++)
                {
                    PathUnits += Vector3.Distance(ListPathPoint[P - 1], ListPathPoint[P]);
                }

                PlannedDestination = Destination;
                PlannedStart = Character.Position;
                HasPlannedPath = true;
            }

            Vector3 Shift = ChunkOrigin.Shift(CombatFrame.FrameOf(Character));
            List<Vector3> ListReached = new List<Vector3>();
            List<Vector3> ListBeyond = new List<Vector3>();
            float Walked = 0f;
            for (int P = 0; P < ListPathPoint.Count; P++)
            {
                if (P > 0)
                {
                    float Length = Vector3.Distance(ListPathPoint[P - 1], ListPathPoint[P]);
                    if (Walked < ReachUnits && Walked + Length > ReachUnits)
                    {
                        Vector3 StopPoint = ChunkOrigin.ModelWorld(Vector3.Lerp(ListPathPoint[P - 1], ListPathPoint[P], (ReachUnits - Walked) / Length), Shift);
                        ListReached.Add(StopPoint);
                        ListBeyond.Add(StopPoint);
                    }

                    Walked += Length;
                }

                Vector3 PathPoint = ChunkOrigin.ModelWorld(ListPathPoint[P], Shift);
                if (Walked <= ReachUnits + .01f)
                {
                    ListReached.Add(PathPoint);
                }
                else
                {
                    if (ListBeyond.Count == 0 && ListReached.Count > 0)
                    {
                        ListBeyond.Add(ListReached[ListReached.Count - 1]);
                    }

                    ListBeyond.Add(PathPoint);
                }
            }

            MapManager.AddGroundPath(ListReached, 3f, new Color(120, 190, 255, 230));
            MapManager.AddGroundPath(ListBeyond, 3f, new Color(255, 110, 60, 230));
        }

        // How far the walk to the destination goes, and where the move stops when its distance runs out first.
        public void DrawDistance(CustomSpriteBatch g, string MoveName)
        {
            string DistanceText;
            Color DistanceColor = Color.White;
            if (ListPathPoint.Count < 2)
            {
                DistanceText = "No path";
                DistanceColor = Color.OrangeRed;
            }
            else
            {
                DistanceText = Math.Round(PathUnits / PracticeMath.ToUnits(1f)) + " ft";
                if (PathUnits > ReachUnits + 1f)
                {
                    DistanceText += " (" + MoveName + " stops at " + Math.Round(ReachUnits / PracticeMath.ToUnits(1f)) + " ft)";
                    DistanceColor = Color.OrangeRed;
                }
            }

            EncounterPointer.DrawBesideMouse(g, DistanceText, DistanceColor);
        }
    }
}
