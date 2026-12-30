using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Every lot of a world in one file: its shape, door, town, price and owner.
    /// Lots are small and the AI needs all of them to know where things are, so they are always loaded.
    /// </summary>
    public static class LotFile
    {
        public         const int Format = 2;

        public static void Save(WorldSlot Slot, LotWorld World)
        {
            Save(Slot.LotsPath, World);
        }

        public static void Save(string PathName, LotWorld World)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathName));
            using (FileStream Stream = new FileStream(PathName, FileMode.Create, FileAccess.Write))
            {
                using (BinaryWriter BW = new BinaryWriter(Stream))
                {
                    BW.Write((byte)'L');
                    BW.Write((byte)'S');
                    BW.Write((byte)'L');
                    BW.Write((byte)'1');
                    BW.Write(Format);
                    BW.Write(World.NextId);
                    BW.Write(World.Count);
                    foreach (BuildingZone ActiveLot in World.Lots)
                    {
                        BW.Write(ActiveLot.Id);
                        int Selectedvalue;

                        if (ActiveLot.Structure == null)
                        {
                            Selectedvalue = ActiveLot.StructureId;
                        }
                        else
                        {
                            Selectedvalue = ActiveLot.Structure.Id;
                        }

                        BW.Write(Selectedvalue);
                        BW.Write(ActiveLot.Town);
                        string Name2 = ActiveLot.Name;

                        string NameOrDefault;

                        if (Name2 != null)
                        {
                            NameOrDefault = Name2;
                        }
                        else
                        {
                            NameOrDefault = string.Empty;
                        }

                        BW.Write(NameOrDefault);
                        BW.Write(ActiveLot.Public);
                        BW.Write(ActiveLot.Price);
                        string OwnerId2 = ActiveLot.OwnerId;

                        string OwnerIdOrDefault;

                        if (OwnerId2 != null)
                        {
                            OwnerIdOrDefault = OwnerId2;
                        }
                        else
                        {
                            OwnerIdOrDefault = string.Empty;
                        }

                        BW.Write(OwnerIdOrDefault);
                        BW.Write(ActiveLot.OriginX);
                        BW.Write(ActiveLot.OriginY);
                        BW.Write(ActiveLot.Level);
                        BW.Write(ActiveLot.Graded);
                        BW.Write(ActiveLot.Door.X);
                        BW.Write(ActiveLot.Door.Y);
                        BW.Write(ActiveLot.Door.Z);
                        BW.Write(ActiveLot.Rects.Count);
                        foreach (LotRect ActiveRect in ActiveLot.Rects)
                        {
                            BW.Write(ActiveRect.Center.X);
                            BW.Write(ActiveRect.Center.Y);
                            BW.Write(ActiveRect.Half.X);
                            BW.Write(ActiveRect.Half.Y);
                            BW.Write(ActiveRect.Angle);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Loads every lot into World. Chunks pick their lots up as they are created.
        /// </summary>
        public static void Load(WorldSlot Slot, LotWorld World)
        {
            Load(Slot.GetReadPath(Slot.LotsPath), World);
        }

        public static void Load(string PathName, LotWorld World)
        {
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream))
                {
                    byte[] ArrayMagic = BR.ReadBytes(4);
                    if (ArrayMagic.Length < 4 || ArrayMagic[0] != (byte)'L' || ArrayMagic[1] != (byte)'S' || ArrayMagic[2] != (byte)'L' || ArrayMagic[3] != (byte)'1')
                    {
                        throw new InvalidDataException(PathName + " is not a lot file.");
                    }
        
        
                    int Version = BR.ReadInt32();
                    if (Version != Format)
                    {
                        throw new InvalidDataException(PathName + " is lot format " + Version + ", this build reads " + Format + ".");
                    }
        
        
                    int NextId = BR.ReadInt32();
                    int Count = BR.ReadInt32();
                    for (int I = 0; I < Count; I++)
                    {
                        BuildingZone Lot = new BuildingZone();
                        Lot.Id = BR.ReadInt32();
                        if (Lot.Id <= 0)
                        {
                            throw new InvalidDataException(PathName + " has a lot with id " + Lot.Id + ".");
                        }
        
        
                        Lot.StructureId = BR.ReadInt32();
                        Lot.Town = BR.ReadInt32();
                        Lot.Name = BR.ReadString();
                        Lot.Public = BR.ReadBoolean();
                        Lot.Price = BR.ReadInt32();
                        string Owner = BR.ReadString();
                        if (Owner.Length == 0)
                        {
                            Lot.OwnerId = null;
                        }
                        else
                        {
                            Lot.OwnerId = Owner;
                        }
                        Lot.OriginX = BR.ReadDouble();
                        Lot.OriginY = BR.ReadDouble();
                        Lot.Level = BR.ReadSingle();
                        Lot.Graded = BR.ReadBoolean();
                        Lot.Door = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                        int Rects = BR.ReadInt32();
                        for (int R = 0; R < Rects; R++)
                        {
                            Vector2 Center = new Vector2(BR.ReadSingle(), BR.ReadSingle());
                            Vector2 Half = new Vector2(BR.ReadSingle(), BR.ReadSingle());
                            Lot.Rects.Add(new LotRect(Center, Half, BR.ReadSingle()));
                        }
        
        
                        World.Add(Lot, null);
                    }
        
        
                    if (Stream.Position != Stream.Length)
                    {
                        throw new InvalidDataException(PathName + " has " + (Stream.Length - Stream.Position) + " bytes left after its lots.");
                    }
        
        
                    if (NextId > World.NextId)
                    {
                        World.NextId = NextId;
                    }
                }
            }
        }
    }
}
