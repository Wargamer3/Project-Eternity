using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class LotEdit : WorldEdit
    {
        readonly LotWorld World;
        readonly BuildingZone Lot;
        readonly List<LotRect> ListRectangles;
        string Name;
        int Price;
        bool Public;
        Vector3 Door;

        internal LotEdit(string Label, BuildingZone Lot)
            : base(Label)
        {
            this.Lot = Lot;
            World = WorldStream.Lots;
            ListRectangles = new List<LotRect>(Lot.Rects);
            Name = Lot.Name;
            Price = Lot.Price;
            Public = Lot.Public;
            Door = Lot.Door;
        }

        internal void Commit(WorldEditHistory History)
        {
            World.Refresh(Lot, WorldStream.ByCoord.Values);
            WorldStream.QueueLotsSave(World);
            History.Add(this);
        }

        internal override bool Switch()
        {
            if (World != WorldStream.Lots || World.Find(Lot.Id) != Lot)
            {
                return false;
            }
            List<LotRect> ListCurrent = new List<LotRect>(Lot.Rects);
            Lot.Rects.Clear();
            Lot.Rects.AddRange(ListRectangles);
            ListRectangles.Clear();
            ListRectangles.AddRange(ListCurrent);
            string CurrentName = Lot.Name;
            int CurrentPrice = Lot.Price;
            bool CurrentAccess = Lot.Public;
            Vector3 CurrentDoor = Lot.Door;
            Lot.Name = Name;
            Lot.Price = Price;
            Lot.Public = Public;
            Lot.Door = Door;
            Name = CurrentName;
            Price = CurrentPrice;
            Public = CurrentAccess;
            Door = CurrentDoor;
            World.Refresh(Lot, WorldStream.ByCoord.Values);
            WorldStream.QueueLotsSave(World);
            return true;
        }
    }

    internal sealed class LotPresenceEdit : WorldEdit
    {
        readonly LotWorld World;
        readonly BuildingZone Lot;
        readonly WorldTerrainStroke Grading;
        readonly Structure ExistingHouse;
        readonly Point Storage;
        Structure House;

        internal LotPresenceEdit(string Label, BuildingZone Lot, WorldTerrainStroke Grading, Structure ExistingHouse)
            : base(Label)
        {
            this.Lot = Lot;
            this.Grading = Grading;
            this.ExistingHouse = ExistingHouse;
            if (ExistingHouse != null)
            {
                Storage = new Point(ExistingHouse.StorageChunkX.Value, ExistingHouse.StorageChunkZ.Value);
            }
            World = WorldStream.Lots;
        }

        internal override bool Switch()
        {
            if (World != WorldStream.Lots)
            {
                return false;
            }
            BuildingZone Registered = World.Find(Lot.Id);
            if (Registered != null && Registered != Lot)
            {
                return false;
            }
            if (Registered == Lot)
            {
                House = Lot.Structure;
                if (House != null && !House.PiecesLoaded)
                {
                    StructureFile.LoadPieces(WorldStream.Slot, House.World, House);
                    if (!House.PiecesLoaded)
                    {
                        return false;
                    }
                }
            }
            if (ExistingHouse != null && (!ExistingHouse.Alive || (Registered == Lot && House != ExistingHouse) || (Registered == null && ExistingHouse.Lot != null)))
            {
                return false;
            }
            if (Grading != null && !Grading.Switch())
            {
                return false;
            }
            if (Registered == Lot)
            {
                if (ExistingHouse != null)
                {
                    ExistingHouse.World.ChangeLot(ExistingHouse, null, Storage);
                }
                else if (House != null)
                {
                    House.World.RemoveLotHouse(House);
                }
                World.Remove(Lot);
            }
            else
            {
                World.Add(Lot, WorldStream.ByCoord.Values);
                if (ExistingHouse != null)
                {
                    ExistingHouse.World.ChangeLot(ExistingHouse, Lot, Storage);
                }
                else if (House != null)
                {
                    House.World.ReturnLotHouse(House);
                }
            }
            WorldStream.QueueLotsSave(World);
            return true;
        }
    }
}

