using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The part of a chunk under something a spell raised: its plants are gone for as long as it stands. The undergrowth follows the list of the plants, and the grass is
    // laid anew: both leave the buildings alone.
    public sealed class ClearedGround
    {
        private readonly MapInfo Chunk;
        // Null in a chunk whose plants aren't there yet.
        private readonly List<ScatterSpot> ListPlantBefore;
        private readonly List<ScatterSpot> ListPlantLeft;

        // LocalMiddle: in the frame of the chunk.
        public ClearedGround(MapInfo Chunk, Vector2 LocalMiddle, Vector2 Half, float Angle)
        {
            this.Chunk = Chunk;
            ListPlantBefore = Chunk.Scatter;
            ListPlantLeft = new List<ScatterSpot>();
            GrassDraw.Forget(Chunk);
            if (ListPlantBefore == null)
            {
                return;
            }

            foreach (ScatterSpot Plant in ListPlantBefore)
            {
                if (!SpellBuildingSite.IsInside(Plant.Position, LocalMiddle, Half, Angle))
                {
                    ListPlantLeft.Add(Plant);
                }
            }

            Chunk.Scatter = ListPlantLeft;
        }

        // The chunk may have planted everything anew in the meantime.
        public void GrowBack()
        {
            GrassDraw.Forget(Chunk);
            if (Chunk.Scatter == ListPlantLeft)
            {
                Chunk.Scatter = ListPlantBefore;
            }
        }
    }
}
