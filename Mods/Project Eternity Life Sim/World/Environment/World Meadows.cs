using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The zones of a world where the grass has its own look. Where they overlap, each one covers those before it. A world without any has the common grass everywhere.
    public sealed class WorldMeadows
    {
        public static readonly MeadowLook CommonLook = new MeadowLook(Vector3.One, 1f, 0f);
        // Under this share of the common height, no blade is planted.
        public const float SmallestBladeHeight = 0.1f;

        public readonly List<MeadowZone> ListZone;
        // Goes up each time a zone changes, for what was made from their looks.
        public int Revision { get; private set; }

        public WorldMeadows()
        {
            ListZone = new List<MeadowZone>();
        }

        public void Read(BinaryReader BR)
        {
            ListZone.Clear();
            int ZoneCount = BR.ReadInt32();
            for (int Z = 0; Z < ZoneCount; Z++)
            {
                ListZone.Add(new MeadowZone(BR));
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
        }

        public void NoteChange()
        {
            Revision++;
        }

        // A village green without any grass has no ferns, bushes or dead leaves under its trees either.
        public bool HasGrass(Vector2 Place)
        {
            return GetLook(ListZone, Place).BladeHeight >= SmallestBladeHeight;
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
                Look = MeadowLook.Blend(Look, NearZone.Look, NearZone.GetShare(Place));
            }

            return Look;
        }
    }
}
