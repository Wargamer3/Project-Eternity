using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A few tiles baked one after the other in the background, from what was known of the ground and the buildings when the batch started. Neither is ever changed: a chunk or a
    /// building that changes is read again as a new one.
    /// </summary>
    public sealed class PathTileBatch
    {
        private readonly List<PathTileSource> ListSource;
        private readonly List<PathChunkGround> ListGround;
        private readonly List<PathStructure> ListStructure;
        private readonly bool RehearsesSearch;
        private readonly Task Baking;

        public PathTileBatch(List<PathTileSource> ListSource, List<PathChunkGround> ListGround, List<PathStructure> ListStructure, bool RehearsesSearch)
        {
            this.ListSource = ListSource;
            this.ListGround = ListGround;
            this.ListStructure = ListStructure;
            this.RehearsesSearch = RehearsesSearch;
            Baking = Task.Run(Bake);
        }

        public bool IsReady()
        {
            return Baking.IsCompleted;
        }

        public List<PathTileSource> GetBaked()
        {
            Baking.GetAwaiter().GetResult();
            return ListSource;
        }

        private void Bake()
        {
            // The picture comes first. The thread gets its own priority back once this is done.
            Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
            if (RehearsesSearch)
            {
                PathRehearsal.Run();
            }

            foreach (PathTileSource Source in ListSource)
            {
                Source.Bake(ListGround, ListStructure);
            }
        }
    }
}
