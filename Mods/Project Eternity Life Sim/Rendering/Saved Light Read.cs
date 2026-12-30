using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The saved light of a house being read from the world's Lighting folder, away from the drawing. The house must keep its pieces meanwhile.
    /// </summary>
    public sealed class SavedLightRead
    {
        public readonly ulong Fingerprint;

        private readonly int Revision;
        private readonly List<BakedLamp> ListLamp;
        private readonly int LightmapPieceCount;
        private readonly WorldSlot Slot;
        private readonly string VolumePath;
        private readonly string LightmapPath;
        private readonly string ChartsPath;
        private readonly Task<StructureLightBake> Reading;

        public SavedLightRead(Structure House)
        {
            Fingerprint = LightingFile.Fingerprint(House);
            Revision = House.Revision;
            ListLamp = StructureLightBaker.BakedLamps(House);
            List<PlacedPiece> ListPiece = new List<PlacedPiece>();
            PlacedBoxDraw.CopyLightmapPieces(House.Buildings, House.Furniture, ListPiece, new List<Matrix>(), new List<bool>());
            LightmapPieceCount = ListPiece.Count;
            Slot = WorldStream.Slot;
            VolumePath = LightingFile.StructurePath(Slot, House);
            LightmapPath = LightingFile.LightmapPath(Slot, House);
            ChartsPath = LightingFile.ChartsPath(Slot, House);
            Reading = Task.Run(Read);
        }

        public bool HasFinished()
        {
            return Reading.IsCompleted;
        }

        // False when the world holds no light for the house as it is now.
        public bool HasBake()
        {
            return Reading.Result != null;
        }

        public StructureLightBake GetBake()
        {
            return Reading.Result;
        }

        private StructureLightBake Read()
        {
            LightingVolumeData Volume = LightingFile.Read(Slot.GetReadPath(VolumePath), Fingerprint);
            if (Volume == null)
            {
                return null;
            }

            BakedLightmap Lightmap = LightingFile.ReadLightmap(Slot.GetReadPath(LightmapPath), Slot.GetReadPath(ChartsPath), Fingerprint, LightmapPieceCount);
            return new StructureLightBake(Revision, Volume, ListLamp, Lightmap);
        }
    }
}
