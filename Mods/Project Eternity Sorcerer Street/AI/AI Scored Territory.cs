using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIScoredTerritory
    {
        public readonly TerrainSorcererStreet Territory;
        public readonly long Score;

        public AIScoredTerritory(TerrainSorcererStreet Territory, long Score)
        {
            this.Territory = Territory;
            this.Score = Score;
        }

        public static void InsertByScore(List<AIScoredTerritory> ListScoredTerritory, AIScoredTerritory NewScoredTerritory)
        {
            int InsertIndex = ListScoredTerritory.Count;
            for (int S = 0; S < ListScoredTerritory.Count && InsertIndex == ListScoredTerritory.Count; S++)
            {
                if (ListScoredTerritory[S].Score < NewScoredTerritory.Score)
                {
                    InsertIndex = S;
                }
            }

            ListScoredTerritory.Insert(InsertIndex, NewScoredTerritory);
        }
    }
}
