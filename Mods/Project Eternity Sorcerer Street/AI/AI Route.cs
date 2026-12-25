using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// One way for a piece to reach a square, with what it is worth to the AI.
    /// </summary>
    public sealed class AIRoute
    {
        public readonly TerrainSorcererStreet Terrain;
        public readonly float Heading;
        public readonly float FirstDirection;
        public readonly int StepCount;
        public readonly int Score;
        public readonly List<SorcererStreetMap.Checkpoints> ListPassedCheckpoint;

        public AIRoute(TerrainSorcererStreet Terrain, float Heading, float FirstDirection, int StepCount, int Score, List<SorcererStreetMap.Checkpoints> ListPassedCheckpoint)
        {
            this.Terrain = Terrain;
            this.Heading = Heading;
            this.FirstDirection = FirstDirection;
            this.StepCount = StepCount;
            this.Score = Score;
            this.ListPassedCheckpoint = ListPassedCheckpoint;
        }
    }
}
