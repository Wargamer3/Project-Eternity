using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The regions of a world with their own ground, snow and sea, and the paint of the ground brush over them. Where regions overlap, each one covers those before
    // it. A world without any has the common grass everywhere.
    public sealed class WorldMeadows
    {
        public static readonly MeadowLook CommonLook = new MeadowLook(Vector3.One, 1f, 0f);
        // Under this share of the common height, no blade is planted.
        public const float SmallestBladeHeight = 0.1f;
        // Where more of the ground than this is something else than grass, nothing of a wood lies.
        private const float MostCoveredShare = 0.6f;

        public readonly List<MeadowZone> ListZone;
        // The paint of each painted chunk, in large cells.
        public readonly Dictionary<Point, GroundPaintSummary> DicPaintByCell;
        // Goes up each time a region or the paint changes, for what was made from their looks.
        public int Revision { get; private set; }
        // The same, for the changes that touch the snow alone.
        public int SnowRevision { get; private set; }
        private bool ChangesSnow;
        // Whether some place of the world has each layer. The revision goes up each time that changes.
        private readonly bool[] ArrayUsedLayer;
        public int LayerRevision { get; private set; }

        public WorldMeadows()
        {
            ListZone = new List<MeadowZone>();
            DicPaintByCell = new Dictionary<Point, GroundPaintSummary>();
            ArrayUsedLayer = new bool[WorldGrounds.MostLayers];
        }

        public void Read(BinaryReader BR, float ChunkSize)
        {
            ListZone.Clear();
            int ZoneCount = BR.ReadInt32();
            for (int Z = 0; Z < ZoneCount; Z++)
            {
                ListZone.Add(new MeadowZone(BR));
            }

            DicPaintByCell.Clear();
            int PaintedCount = BR.ReadInt32();
            for (int P = 0; P < PaintedCount; P++)
            {
                Point Cell = new Point(BR.ReadInt32(), BR.ReadInt32());
                DicPaintByCell.Add(Cell, new GroundPaintSummary(BR, ChunkSize));
            }

            NoteChange();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(ListZone.Count);
            foreach (MeadowZone SavedZone in ListZone)
            {
                SavedZone.Write(BW);
            }

            BW.Write(DicPaintByCell.Count);
            foreach (KeyValuePair<Point, GroundPaintSummary> PaintEntry in DicPaintByCell)
            {
                BW.Write(PaintEntry.Key.X);
                BW.Write(PaintEntry.Key.Y);
                PaintEntry.Value.Write(BW);
            }
        }

        public void NoteChange()
        {
            Revision++;
            bool ChangedSnow = ChangesSnow;
            ChangesSnow = false;
            foreach (MeadowZone ActiveZone in ListZone)
            {
                ChangesSnow |= ActiveZone.SnowThickness != 1f;
            }

            if (ChangesSnow || ChangedSnow)
            {
                SnowRevision++;
            }

            for (int L = 0; L < ArrayUsedLayer.Length; L++)
            {
                SetUsed(L, HasLayer(L));
            }
        }

        private bool HasLayer(int Layer)
        {
            foreach (MeadowZone ActiveZone in ListZone)
            {
                if (ActiveZone.Layer == Layer)
                {
                    return true;
                }
            }

            foreach (GroundPaintSummary Paint in DicPaintByCell.Values)
            {
                if (Paint.UsesLayer(Layer))
                {
                    return true;
                }
            }

            return false;
        }

        private void SetUsed(int Layer, bool IsUsed)
        {
            if (ArrayUsedLayer[Layer] != IsUsed)
            {
                ArrayUsedLayer[Layer] = IsUsed;
                LayerRevision++;
            }
        }

        public bool UsesLayer(int Layer)
        {
            return ArrayUsedLayer[Layer];
        }

        // The brush is about to paint a layer.
        public void AskLayer(int Layer)
        {
            SetUsed(Layer, true);
        }

        // Takes the paint a chunk has now.
        public void HoldPaint(MapInfo Chunk, float ChunkSize)
        {
            Point Cell = new Point(Chunk.ChunkX, Chunk.ChunkZ);
            DicPaintByCell.Remove(Cell);
            if (Chunk.Paint != null)
            {
                DicPaintByCell.Add(Cell, new GroundPaintSummary(Chunk.Paint, ChunkSize));
            }

            NoteChange();
        }

        // A village green without any grass has no ferns, bushes or dead leaves under its trees either. Site is in units from the corner of the chunk.
        public bool HasGrass(MapInfo Chunk, float ChunkSize, Vector2 Site)
        {
            MeadowLook Look = GetLook(ListZone, Chunk, ChunkSize, Site);
            return Look.BladeHeight >= SmallestBladeHeight && Look.GetCoveredShare(GroundPictures.GetGrounds()) - Look.BareShare < MostCoveredShare;
        }

        public List<MeadowZone> GetZonesIn(Vector2 Low, Vector2 High)
        {
            List<MeadowZone> ListNearZone = new List<MeadowZone>();
            foreach (MeadowZone NearZone in ListZone)
            {
                if (NearZone.Overlaps(Low, High))
                {
                    ListNearZone.Add(NearZone);
                }
            }

            return ListNearZone;
        }

        public static MeadowLook GetLook(List<MeadowZone> ListNearZone, Vector2 Place)
        {
            MeadowLook Look = CommonLook;
            foreach (MeadowZone NearZone in ListNearZone)
            {
                float Share = NearZone.GetShare(Place);
                if (Share > 0f)
                {
                    Look = NearZone.GetLookOver(Look, Share);
                }
            }

            return Look;
        }

        // The look of a place of a chunk, with its paint. Site is in units from the corner of the chunk.
        public static MeadowLook GetLook(List<MeadowZone> ListNearZone, MapInfo Chunk, float ChunkSize, Vector2 Site)
        {
            MeadowLook Look = GetLook(ListNearZone, new Vector2(Chunk.ChunkX, Chunk.ChunkZ) * ChunkSize + Site);
            if (Chunk.Paint == null)
            {
                return Look;
            }

            return Chunk.Paint.GetLookOver(Look, Site);
        }

        // How thick the snow lies at a place of the world, next to what fell.
        public float GetSnowThickness(Vector2 Place)
        {
            float Thickness = 1f;
            if (!ChangesSnow)
            {
                return Thickness;
            }

            foreach (MeadowZone ActiveZone in ListZone)
            {
                Thickness = MathHelper.Lerp(Thickness, ActiveZone.SnowThickness, ActiveZone.GetShare(Place));
            }

            return Thickness;
        }
    }
}
