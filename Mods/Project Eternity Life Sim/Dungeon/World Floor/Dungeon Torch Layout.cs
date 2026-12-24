using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hangs the torches of a room and its halls: from the middle of each wall outward, never two close together.
    public sealed class DungeonTorchLayout
    {
        const string TorchName = "Hearthvale Wall Torch";
        const float Spacing = 5f * DungeonKit.CellSize;
        const float Reach = 8f * DungeonKit.CellSize;
        const float Intensity = 1.6f;
        // A wall shorter than this many cells holds no torch.
        const int ShortestWallCells = 2;

        readonly DungeonFloorPlan Plan;
        readonly DungeonRoomLayout Room;
        // Where the torches already hang, on the front of their walls.
        readonly List<Vector2> ListTorchPoint;

        public DungeonTorchLayout(DungeonFloorPlan Plan, DungeonRoomLayout Room)
        {
            this.Plan = Plan;
            this.Room = Room;
            ListTorchPoint = new List<Vector2>();
        }

        public void HangTorches(DungeonWallRun Run)
        {
            int CellCount = Convert.ToInt32(Run.GetLength() / DungeonKit.CellSize);
            if (CellCount < ShortestWallCells)
            {
                return;
            }

            // Middle, one after, one before, two after, and so on.
            int CellIndex = CellCount / 2;
            for (int C = 0; C < CellCount; C++)
            {
                if (C % 2 == 0)
                {
                    CellIndex -= C;
                }
                else
                {
                    CellIndex += C;
                }

                if (CellIndex >= 0 && CellIndex < CellCount && ListTorchPoint.Count < StructureLightBaker.MaxLamps)
                {
                    HangTorch(Run, Run.Start + Run.GetDirection() * DungeonKit.CellSize * (CellIndex + 0.5f));
                }
            }
        }

        void HangTorch(DungeonWallRun Run, Vector2 FrontPoint)
        {
            foreach (Vector2 TorchPoint in ListTorchPoint)
            {
                if (Vector2.DistanceSquared(TorchPoint, FrontPoint) < Spacing * Spacing)
                {
                    return;
                }
            }

            Vector2 Facing = Run.GetFacing();
            Vector2 LitPoint = (FrontPoint + Facing * DungeonKit.CellSize * 0.5f) / DungeonKit.CellSize;
            DungeonCell LitCell = Plan.Floor.At(Convert.ToInt32(MathF.Floor(LitPoint.X)), Convert.ToInt32(MathF.Floor(LitPoint.Y)));
            if (Plan.IsStep(LitCell) || LitCell.Role == DungeonRole.Door)
            {
                return;
            }

            FurnitureItem Torch = BuildPlan.MakeFurniture(TorchName, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Torch.Angle = MathF.Atan2(-Facing.X, Facing.Y);
            Torch.Position = new Vector3(FrontPoint + Facing * Torch.Length * 0.5f, Plan.GetLevel(LitCell) + BuildCatalog.Find(TorchName).Mount * PracticeMath.UnitsPerMeter);
            Torch.LightReach = Reach;
            Torch.LightIntensity = Intensity;
            Room.ListFurniture.Add(Torch);
            ListTorchPoint.Add(FrontPoint);
        }
    }
}
