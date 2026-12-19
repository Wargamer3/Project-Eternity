using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much room each walkable cell of the shown floor has above it in the buildings near the focus, found by casting upward a few
    // cells at a time each frame: green fits a standing character, yellow a crouching one, orange a crawling one, red none.
    sealed class HeadroomOverlay
    {
        const long FrameBudget = 4;
        const int MaximumCells = 3000;
        // Rays start above the floor so rugs and thresholds do not count as a ceiling.
        const float StartAbove = 8f;

        readonly Queue<Vector3> QueueCells;
        int TotalCells;
        int CheckedCells;
        int LowCells;

        public HeadroomOverlay()
        {
            QueueCells = new Queue<Vector3>();
        }

        public void Build(OverlayArea Area, SceneDiagnostics Diagnostics)
        {
            QueueCells.Clear();
            CheckedCells = 0;
            LowCells = 0;
            foreach (Structure NearHouse in Area.ListHouses)
            {
                InteriorSurvey Survey = Diagnostics.GetSurvey(NearHouse);
                if (Area.Floor >= Survey.ListStoreys.Count)
                {
                    continue;
                }
                InteriorStorey Storey = Survey.ListStoreys[Area.Floor];
                Vector3 Origin = OverlayArea.GetHouseOrigin(NearHouse);
                for (int C = 0; C < Storey.ArrayWalkable.Length && QueueCells.Count < MaximumCells; C++)
                {
                    if (!Storey.ArrayWalkable[C])
                    {
                        continue;
                    }
                    Vector2 Center = Survey.GetCellCenter(C);
                    Vector3 Point = Origin + new Vector3(Center.X, Storey.Surface, Center.Y);
                    if (Area.IsNear(Point))
                    {
                        QueueCells.Enqueue(Point);
                    }
                }
            }
            TotalCells = QueueCells.Count;
        }

        public bool IsChecking()
        {
            return QueueCells.Count > 0;
        }

        // Casts the frame's share of rays and adds a dot per checked cell.
        public void Advance(IList<MapInfo> Chunks, OverlaySketch Sketch)
        {
            Stopwatch Clock = Stopwatch.StartNew();
            float Highest = BuildFloor.Story * 2f;
            while (QueueCells.Count > 0 && Clock.ElapsedMilliseconds < FrameBudget)
            {
                Vector3 Floor = QueueCells.Dequeue();
                Ray Up = new Ray(Floor + new Vector3(0f, StartAbove, 0f), Vector3.Up);
                float Room = Highest + StartAbove;
                ChunkSurfaceHit Hit;
                if (ChunkSolidQuery.TryRay(Chunks, Up, Highest, int.MaxValue, out Hit))
                {
                    Room = Hit.Distance + StartAbove;
                }
                Color Tint = GetRoomColor(Room);
                if (Room < NavMeshLimits.StandingHeight)
                {
                    LowCells++;
                }
                Sketch.AddDot(Floor + new Vector3(0f, 1f, 0f), Tint);
                CheckedCells++;
            }
        }

        static Color GetRoomColor(float Room)
        {
            if (Room >= NavMeshLimits.StandingHeight)
            {
                return Color.LightGreen;
            }
            if (Room >= NavMeshLimits.CrouchHeight)
            {
                return Color.Yellow;
            }
            if (Room >= NavMeshLimits.CrawlHeight)
            {
                return Color.Orange;
            }
            return Color.Red;
        }

        public void AddLegend(List<string> ListLegend)
        {
            ListLegend.Add("Checked " + CheckedCells + "/" + TotalCells + " cells, " + LowCells + " too low to stand");
            ListLegend.Add("Stand " + GetMeters(NavMeshLimits.StandingHeight) + ", crouch " + GetMeters(NavMeshLimits.CrouchHeight) + ", crawl " + GetMeters(NavMeshLimits.CrawlHeight));
            ListLegend.Add("Green stand, yellow crouch, orange crawl, red blocked.");
        }

        static string GetMeters(float Units)
        {
            return (Units / PracticeMath.UnitsPerMeter).ToString("0.00") + " m";
        }
    }
}
