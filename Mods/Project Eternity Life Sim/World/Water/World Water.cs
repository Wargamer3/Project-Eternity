using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The kinds of rivers and lakes of a world. Each water holds the place of its look in the list.
    public sealed class WorldWater
    {
        // The looks every world starts with, by their place.
        public const int Tropical = 0;
        public const int Northern = 1;
        public const int Cave = 2;
        public const int Clear = 3;
        public const int Stream = 4;
        // The shaders have room for this many looks.
        public const int MostLooks = 8;

        // For a map without a saved world.
        private static readonly WorldWater CommonWater = new WorldWater();

        public readonly List<WaterLook> ListLook;
        // Goes up each time one of them changes, for what was made from them.
        public int Revision { get; private set; }

        public WorldWater()
        {
            ListLook = new List<WaterLook>();
            ListLook.Add(new WaterLook("Tropical", new Vector3(0.18f, 0.72f, 0.48f), new Vector3(0.02f, 0.35f, 0.38f), 0.85f));
            ListLook.Add(new WaterLook("Northern", new Vector3(0.62f, 0.74f, 0.82f), new Vector3(0.02f, 0.08f, 0.22f), 0.7f));
            ListLook.Add(new WaterLook("Cave", new Vector3(0.05f, 0.08f, 0.06f), new Vector3(0.01f, 0.02f, 0.02f), 0.15f));
            WaterLook ClearLook = new WaterLook("Clear", new Vector3(0.45f, 0.82f, 0.88f), new Vector3(0.03f, 0.3f, 0.4f), 0.8f);
            ClearLook.BankFroth = 0.6f;
            ClearLook.BrokenLight = 0.2f;
            ClearLook.FallFroth = 0.55f;
            ListLook.Add(ClearLook);
            WaterLook StreamLook = new WaterLook("Stream", new Vector3(0.36f, 0.55f, 0.45f), new Vector3(0.17f, 0.33f, 0.29f), 0.85f);
            StreamLook.BrokenLight = 0.06f;
            StreamLook.FallFroth = 0.05f;
            StreamLook.CurrentShare = 1f;
            StreamLook.BedShare = 1f;
            ListLook.Add(StreamLook);
        }

        // Those of the open world.
        public static WorldWater GetCurrent()
        {
            if (WorldStream.Slot == null)
            {
                return CommonWater;
            }

            return WorldStream.Slot.Waters;
        }

        public static WaterLookStyle GetStyle(int Look)
        {
            return GetCurrent().ListLook[Look].GetStyle();
        }

        public void NoteChange()
        {
            Revision++;
        }

        public void Read(BinaryReader BR)
        {
            ListLook.Clear();
            int LookCount = BR.ReadInt32();
            for (int L = 0; L < LookCount; L++)
            {
                ListLook.Add(new WaterLook(BR));
            }

            NoteChange();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(ListLook.Count);
            foreach (WaterLook SavedLook in ListLook)
            {
                SavedLook.Write(BW);
            }
        }
    }
}
