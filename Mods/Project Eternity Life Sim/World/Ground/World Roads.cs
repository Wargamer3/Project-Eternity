using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the roads of a world look, one for each of their kinds.
    public sealed class WorldRoads
    {
        // From the one drawn first, under the others, to the one drawn over them all.
        public enum Kinds { FrontPath, CartTrack, DirtRoad, DirtStreet, StoneStreet }

        public const int KindCount = 5;

        // One for each of the kinds, in their order.
        public readonly List<RoadLook> ListLook;
        public int Revision { get; private set; }

        public WorldRoads()
        {
            ListLook = new List<RoadLook>();
            ListLook.Add(new RoadLook(new GroundMaterial("Earth", new Vector2(96f)), 0f, 0f));
            ListLook.Add(new RoadLook(new GroundMaterial("Earth", new Vector2(96f)), 0f, 1f));
            ListLook.Add(new RoadLook(new GroundMaterial("Earth", new Vector2(96f)), 0f, 0f));
            ListLook.Add(new RoadLook(new GroundMaterial("Earth", new Vector2(96f)), 0f, 0f));
            ListLook.Add(new RoadLook(new GroundMaterial("Cobbles", new Vector2(81.92f)), 0.27f, 0f));
        }

        public void NoteChange()
        {
            Revision++;
        }

        public static string GetName(Kinds Kind)
        {
            switch (Kind)
            {
                case Kinds.FrontPath:
                    return "Front path";

                case Kinds.CartTrack:
                    return "Cart track";

                case Kinds.DirtRoad:
                    return "Dirt road";

                case Kinds.DirtStreet:
                    return "Dirt street";

                default:
                    return "Stone street";
            }
        }

        public void Read(BinaryReader BR)
        {
            for (int K = 0; K < KindCount; K++)
            {
                ListLook[K] = new RoadLook(BR);
            }

            NoteChange();
        }

        public void Write(BinaryWriter BW)
        {
            foreach (RoadLook SavedLook in ListLook)
            {
                SavedLook.Write(BW);
            }
        }
    }
}
