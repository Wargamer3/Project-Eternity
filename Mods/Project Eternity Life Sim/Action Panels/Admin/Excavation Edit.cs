using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ExcavationEdit : WorldEdit
    {
        internal readonly WorldEditHistory History;
        readonly WorldSlot Slot;
        readonly Point Cell;
        // In the chunk's frame, dug and undone together.
        readonly List<TerrainCut> ListShape;
        bool Recorded;
        internal bool Applied { get; private set; }

        internal ExcavationEdit(WorldEditHistory History, MapInfo Chunk, Vector3 Start, Vector3 End, float Radius, TerrainStroke Brush)
            : this(History, Chunk, new List<TerrainCut> { ExcavationBrush.CreateCut(Start, End, Radius, Brush) }, Brush)
        {
        }

        internal ExcavationEdit(WorldEditHistory History, MapInfo Chunk, List<TerrainCut> ListShape, TerrainStroke Brush)
            : base(Brush.ToString())
        {
            this.History = History;
            Slot = WorldStream.Slot;
            Cell = new Point(Chunk.ChunkX, Chunk.ChunkZ);
            this.ListShape = ListShape;
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot || Slot == null)
            {
                return false;
            }
            return TerrainDigging.Begin(WorldStream.ChunkAt(Cell.X, Cell.Y, true), ListShape, this);
        }

        internal void Published()
        {
            Applied = !Applied;
            if (Recorded)
            {
                History.FinishStep(Applied);
            }
            else
            {
                History.Add(this);
                Recorded = true;
            }
        }
    }
}
