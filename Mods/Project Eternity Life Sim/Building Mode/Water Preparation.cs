using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The surfaces of a chunk's water while they are made away from the game, before anyone looks at them.
    internal sealed class WaterPreparation
    {
        // Its own copies: water keeps what it last worked out about its shores, which the game asks for at the same time.
        private readonly List<WaterVolume> ListWater;
        private readonly HeightField Ground;
        private readonly Task Making;
        private List<WaterSheet> ListSheets;

        public WaterPreparation(IList<WaterVolume> Volumes, HeightField Ground)
        {
            ListWater = new List<WaterVolume>();
            foreach (WaterVolume ChunkWater in Volumes)
            {
                ListWater.Add(ChunkWater.Copy());
            }

            this.Ground = Ground;
            Making = Task.Run(MakeSheets);
        }

        private void MakeSheets()
        {
            ListSheets = WaterMesh.Build(ListWater, Ground);
        }

        // Waits for what is left to make.
        public List<WaterSheet> GetSheets()
        {
            Making.GetAwaiter().GetResult();
            return ListSheets;
        }
    }
}
