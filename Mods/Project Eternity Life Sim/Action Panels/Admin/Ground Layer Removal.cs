using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Takes a layer out of the world: its place in the list, its paint in every painted chunk, and the regions made of it. Those after it move one place down.
    internal sealed class GroundLayerRemoval : WorldEdit
    {
        private readonly WorldSlot Slot;
        private readonly GroundLooksEdit Looks;
        // The regions and the paint the world had before the last switch.
        private readonly List<MeadowZone> ListWaitingZone;
        private readonly Dictionary<Point, GroundPaint> DicWaitingByCell;

        // Removes the layer at once.
        public GroundLayerRemoval(int Layer)
            : base("Remove ground layer")
        {
            Slot = WorldStream.Slot;
            byte[] ArrayBefore = GroundLooksEdit.TakeLooks(Slot);
            Slot.Grounds.ListLayer.RemoveAt(Layer);
            Slot.Grounds.NoteChange();
            Looks = new GroundLooksEdit(Label, ArrayBefore);
            ListWaitingZone = new List<MeadowZone>(Slot.Meadows.ListZone);
            RemoveFromZones(Layer);
            DicWaitingByCell = new Dictionary<Point, GroundPaint>();
            foreach (Point Cell in new List<Point>(Slot.Meadows.DicPaintByCell.Keys))
            {
                MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
                DicWaitingByCell.Add(Cell, Chunk.Paint);
                Chunk.Paint = new GroundPaint(Chunk.Paint);
                Chunk.Paint.RemoveLayer(Layer);
                NotePaint(Chunk);
            }
        }

        private void RemoveFromZones(int Layer)
        {
            List<MeadowZone> ListZone = Slot.Meadows.ListZone;
            for (int Z = 0; Z < ListZone.Count; Z++)
            {
                MeadowZone ActiveZone = ListZone[Z];
                int NewLayer = ActiveZone.Layer;
                float NewShare = ActiveZone.LayerShare;
                if (NewLayer == Layer)
                {
                    NewLayer = MeadowZone.NoLayer;
                    NewShare = 0f;
                }
                else if (NewLayer > Layer)
                {
                    NewLayer--;
                }

                ListZone[Z] = new MeadowZone(ActiveZone.Name, ActiveZone.Shape, ActiveZone.EdgeWidth, ActiveZone.HasOwnGrass, ActiveZone.Look, NewLayer, NewShare, ActiveZone.SnowThickness, ActiveZone.Sea);
            }

            Slot.Meadows.NoteChange();
        }

        internal override bool Switch()
        {
            if (!Looks.Switch())
            {
                return false;
            }

            List<MeadowZone> ListReplacedZone = new List<MeadowZone>(Slot.Meadows.ListZone);
            Slot.Meadows.ListZone.Clear();
            Slot.Meadows.ListZone.AddRange(ListWaitingZone);
            ListWaitingZone.Clear();
            ListWaitingZone.AddRange(ListReplacedZone);
            foreach (Point Cell in new List<Point>(DicWaitingByCell.Keys))
            {
                MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
                GroundPaint Replaced = Chunk.Paint;
                Chunk.Paint = DicWaitingByCell[Cell];
                DicWaitingByCell[Cell] = Replaced;
                NotePaint(Chunk);
            }

            Slot.Meadows.NoteChange();
            return true;
        }

        private void NotePaint(MapInfo Chunk)
        {
            Chunk.PaintRevision++;
            Slot.Meadows.HoldPaint(Chunk, Slot.ChunkSize);
            WorldStream.QueueChunkSave(Chunk);
        }
    }
}
