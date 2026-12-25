using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A length-delimited snapshot avoids repeated ByteWriter reallocations and
    // preserves authored/generated layouts across future generator changes.
    public static class DungeonSnapshot
    {
        const int Format = 5;
        // The first one with what each room is like.
        const int RoomKindFormat = 2;
        // The first one with the theme of the dungeon.
        const int ThemeFormat = 3;
        // The first one with the gates and their keys.
        const int GateFormat = 4;
        // The first one with the fountains.
        const int FountainFormat = 5;

        public static byte[] Write(DungeonRun Run, bool IncludeOccupants = true)
        {
            using MemoryStream Stream = new MemoryStream();
            using BinaryWriter W = new BinaryWriter(Stream);
            W.Write(Format);
            W.Write(Run.Theme.Name);
            W.Write(Run.GenerationVersion);
            W.Write(Run.Width);
            W.Write(Run.Height);
            W.Write(Run.Wing);
            W.Write(Run.Floors.Count);
            List<int> ListFloorIndex = new List<int>(Run.Floors.Keys);
            ListFloorIndex.Sort();
            foreach (int FloorIndex in ListFloorIndex)
            {
                DungeonFloor F = Run.Floors[FloorIndex];
                W.Write(F.Index);
                W.Write(F.Width);
                W.Write(F.Height);
                W.Write(F.GenerationVersion);
                W.Write(F.VisualSeed);
                W.Write(F.Populated);
                W.Write(F.EntryX);
                W.Write(F.EntryY);
                W.Write(F.UpX);
                W.Write(F.UpY);
                W.Write(F.DownX);
                W.Write(F.DownY);
                W.Write(F.EntryLeaves);
                DungeonCell[] ArrayCells2 = F.Cells;

                int? Length2 = null;

                if (ArrayCells2 != null)
                {
                    Length2 = ArrayCells2.Length;
                }

                int? Length3 = Length2;

                int LengthOrDefault;

                if (Length3 != null)
                {
                    LengthOrDefault = Length3.Value;
                }
                else
                {
                    LengthOrDefault = 0;
                }

                W.Write(LengthOrDefault);
                if (F.Cells != null)
                {
                    foreach (DungeonCell C in F.Cells)
                    {
                        W.Write((byte)C.Role);
                        W.Write(C.Height);
                        string Model2 = C.Model;

                        string ModelOrDefault;

                        if (Model2 != null)
                        {
                            ModelOrDefault = Model2;
                        }
                        else
                        {
                            ModelOrDefault = "";
                        }

                        W.Write(ModelOrDefault);
                        W.Write(C.ModuleId);
                        W.Write(C.Rotation);
                        W.Write(C.RoomId);
                        W.Write(C.Reserved);
                        W.Write(C.North);
                        W.Write(C.East);
                        W.Write(C.South);
                        W.Write(C.West);
                    }
                }
        
                W.Write(F.Rooms.Count);
                for (int I = 0; I < F.Rooms.Count; I++)
                {
                    Rectangle B = F.Rooms[I];
                    W.Write(B.X);
                    W.Write(B.Y);
                    W.Write(B.Width);
                    W.Write(B.Height);
                    DungeonRoom D;
                    if (I < F.RoomDetails.Count)
                    {
                        D = F.RoomDetails[I];
                    }
                    else
                    {
                        D = new DungeonRoom
                        {
                            Bounds = B
                        };
                    }
                    W.Write((byte)D.Purpose);
                    W.Write(D.TileStyle);
                    W.Write(D.Elevation);
                    string KindPath = string.Empty;
                    if (D.Kind != null)
                    {
                        KindPath = D.Kind.RelativePath;
                    }

                    W.Write(KindPath);
                }
        
                W.Write(F.Connections.Count);
                foreach (DungeonLink L in F.Connections)
                {
                    W.Write(L.A);
                    W.Write(L.B);
                    W.Write(L.Width);
                    W.Write(L.Shortcut);
                }
        
                W.Write(F.Objects.Count);
                foreach (DungeonObject O in F.Objects)
                {
                    W.Write(O.X);
                    W.Write(O.Y);
                    W.Write(O.Opened);
                    W.Write(O.Gold);
                    string Item2 = O.Item;

                    string ItemOrDefault;

                    if (Item2 != null)
                    {
                        ItemOrDefault = Item2;
                    }
                    else
                    {
                        ItemOrDefault = "";
                    }

                    W.Write(ItemOrDefault);
                    W.Write(O.Amount);
                }
        
                W.Write(F.Spawns.Count);
                foreach (DungeonSpawn S in F.Spawns)
                {
                    W.Write(S.X);
                    W.Write(S.Y);
                    W.Write((byte)S.Kind);
                    string Name2 = S.Name;

                    string NameOrDefault;

                    if (Name2 != null)
                    {
                        NameOrDefault = Name2;
                    }
                    else
                    {
                        NameOrDefault = "";
                    }

                    W.Write(NameOrDefault);
                    string Model3 = S.Model;

                    string ModelOrDefault2;

                    if (Model3 != null)
                    {
                        ModelOrDefault2 = Model3;
                    }
                    else
                    {
                        ModelOrDefault2 = "";
                    }

                    W.Write(ModelOrDefault2);
                    PlayerCharacter Body2 = S.Body;

                    int? CurrentHP2 = null;

                    if (Body2 != null)
                    {
                        CurrentHP2 = Body2.CurrentHP;
                    }

                    int? CurrentHP3 = CurrentHP2;

                    int CurrentHPOrDefault;

                    if (CurrentHP3 != null)
                    {
                        CurrentHPOrDefault = CurrentHP3.Value;
                    }
                    else
                    {
                        CurrentHPOrDefault = S.HP;
                    }

                    W.Write(CurrentHPOrDefault);
                    PlayerCharacter Body3 = S.Body;

                    int? MaxHP2 = null;

                    if (Body3 != null)
                    {
                        MaxHP2 = Body3.MaxHP;
                    }

                    int? MaxHP3 = MaxHP2;

                    int MaxHPOrDefault;

                    if (MaxHP3 != null)
                    {
                        MaxHPOrDefault = MaxHP3.Value;
                    }
                    else
                    {
                        MaxHPOrDefault = Math.Max(1, S.HP);
                    }

                    W.Write(MaxHPOrDefault);
                    W.Write(S.Purse);
                    string Drop2 = S.Drop;

                    string DropOrDefault;

                    if (Drop2 != null)
                    {
                        DropOrDefault = Drop2;
                    }
                    else
                    {
                        DropOrDefault = "";
                    }

                    W.Write(DropOrDefault);
                    W.Write(S.Paid);
                    W.Write(S.Freed);
                    W.Write((int)S.Trade);
                    Vector3 P;

                    PlayerCharacter Body4 = S.Body;

                    Vector3? Position2 = null;

                    if (Body4 != null)
                    {
                        Position2 = Body4.Position;
                    }

                    Vector3? Position3 = Position2;

                    if (Position3 != null)
                    {
                        P = Position3.Value;
                    }
                    else
                    {
                        P = new Vector3((S.X + 0.5f) * DungeonView.Cell, (S.Y + 0.5f) * DungeonView.Cell, 0);
                    }
                    W.Write(P.X);
                    W.Write(P.Y);
                    W.Write(P.Z);
                }

                WriteLocks(F, W);
                WriteFountains(F, W);
            }
        
            List<string> ListCharacterId = new List<string>();
            if (IncludeOccupants)
            {
                ListCharacterId.AddRange(Run.FloorOf.Keys);
            }
            W.Write(ListCharacterId.Count);
            ListCharacterId.Sort(StringComparer.Ordinal);
            foreach (string Id in ListCharacterId)
            {
                W.Write(Id);
                W.Write(Run.FloorOf[Id]);
                Run.CellX.TryGetValue(Id, out int CellX);
                Run.CellY.TryGetValue(Id, out int CellY);
                W.Write(CellX);
                W.Write(CellY);
                if (!Run.PosX.TryGetValue(Id, out float PositionX))
                {
                    PositionX = (CellX + 0.5f) * DungeonView.Cell;
                }
                if (!Run.PosY.TryGetValue(Id, out float PositionY))
                {
                    PositionY = (CellY + 0.5f) * DungeonView.Cell;
                }
                W.Write(PositionX);
                W.Write(PositionY);
                Run.Altitude.TryGetValue(Id, out float Altitude);
                Run.Facing.TryGetValue(Id, out float Facing);
                W.Write(Altitude);
                W.Write(Facing);
            }

            W.Flush();
            return Stream.ToArray();
        }

        static void WriteLocks(DungeonFloor Floor, BinaryWriter Writer)
        {
            Writer.Write(Floor.KeyCount);
            Writer.Write(Floor.ListLock.Count);
            foreach (DungeonLock FloorLock in Floor.ListLock)
            {
                FloorLock.Write(Writer);
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                Writer.Write(FloorChest.HoldsKey);
            }

            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                Writer.Write(WaitingSpawn.HoldsKey);
            }
        }

        static void WriteFountains(DungeonFloor Floor, BinaryWriter Writer)
        {
            Writer.Write(Floor.ListFountain.Count);
            foreach (DungeonFountain FloorFountain in Floor.ListFountain)
            {
                FloorFountain.Write(Writer);
            }
        }

        static void ReadFountains(BinaryReader Reader, DungeonFloor Floor)
        {
            int FountainCount = Reader.ReadInt32();
            for (int F = 0; F < FountainCount; F++)
            {
                Floor.ListFountain.Add(new DungeonFountain(Reader));
            }
        }

        static void ReadLocks(BinaryReader Reader, DungeonFloor Floor)
        {
            Floor.KeyCount = Reader.ReadInt32();
            int LockCount = Reader.ReadInt32();
            for (int L = 0; L < LockCount; L++)
            {
                Floor.ListLock.Add(new DungeonLock(Reader));
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                FloorChest.HoldsKey = Reader.ReadBoolean();
            }

            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                WaitingSpawn.HoldsKey = Reader.ReadBoolean();
            }
        }

        public static void Read(byte[] Data, DungeonRun Run)
        {
            using BinaryReader R = new BinaryReader(new MemoryStream(Data, false));
            int SnapshotFormat = R.ReadInt32();
            Run.Theme = DungeonTheme.GetFormerTheme(Run.Seed);
            if (SnapshotFormat >= ThemeFormat)
            {
                Run.Theme = DungeonTheme.GetNamedTheme(R.ReadString());
            }

            Run.GenerationVersion = R.ReadInt32();
            Run.Width = R.ReadInt32();
            Run.Height = R.ReadInt32();
            Run.Wing = R.ReadInt32();
        
        
            int Floors = R.ReadInt32();
            for (int N = 0; N < Floors; N++)
            {
                DungeonFloor F = new DungeonFloor
                { Index = R.ReadInt32(), Width = R.ReadInt32(), Height = R.ReadInt32(), GenerationVersion = R.ReadInt32(), VisualSeed = R.ReadInt32(), Populated = R.ReadBoolean() };
                F.EntryX = R.ReadInt32();
                F.EntryY = R.ReadInt32();
                F.UpX = R.ReadInt32();
                F.UpY = R.ReadInt32();
                F.DownX = R.ReadInt32();
                F.DownY = R.ReadInt32();
                F.EntryLeaves = R.ReadBoolean();
                int Cells = R.ReadInt32();
                if (Cells > 0)
                {
        
                    F.Cells = new DungeonCell[Cells];
                    for (int I = 0; I < Cells; I++)
                    {
                        DungeonCell C = new DungeonCell
                        { X = I % F.Width, Y = I / F.Width, Role = (DungeonRole)R.ReadByte(), Height = R.ReadInt32(), Model = R.ReadString(), ModuleId = R.ReadInt32(), Rotation = R.ReadInt32(), RoomId = R.ReadInt32(), Reserved = R.ReadBoolean() };
                        C.North = R.ReadInt32();
                        C.East = R.ReadInt32();
                        C.South = R.ReadInt32();
                        C.West = R.ReadInt32();
                        F.Cells[I] = C;
                    }
                }
        
                List<string> ListRoomKindPath = new List<string>();
                int Rooms = R.ReadInt32();
                for (int I = 0; I < Rooms; I++)
                {
                    Rectangle B = new Rectangle(R.ReadInt32(), R.ReadInt32(), R.ReadInt32(), R.ReadInt32());
                    F.Rooms.Add(B);
                    F.RoomDetails.Add(new DungeonRoom { Bounds = B, Purpose = (DungeonPurpose)R.ReadByte(), TileStyle = R.ReadInt32(), Elevation = R.ReadInt32() });
                    if (SnapshotFormat >= RoomKindFormat)
                    {
                        ListRoomKindPath.Add(R.ReadString());
                    }
                }
        
                int Links = R.ReadInt32();
                for (int I = 0; I < Links; I++)
                {
                    F.Connections.Add(new DungeonLink { A = R.ReadInt32(), B = R.ReadInt32(), Width = R.ReadInt32(), Shortcut = R.ReadBoolean() });
                }
        
                int Objects = R.ReadInt32();
                for (int I = 0; I < Objects; I++)
                {
                    F.Objects.Add(new DungeonObject { X = R.ReadInt32(), Y = R.ReadInt32(), Opened = R.ReadBoolean(), Gold = R.ReadInt32(), Item = R.ReadString(), Amount = R.ReadInt32() });
                }
        
                int Spawns = R.ReadInt32();
                for (int I = 0; I < Spawns; I++)
                {
                    DungeonSpawn S = new DungeonSpawn
                    { X = R.ReadInt32(), Y = R.ReadInt32(), Kind = (DungeonPersonKind)R.ReadByte(), Name = R.ReadString(), Model = R.ReadString(), HP = R.ReadInt32() };
                    int MaxHP = R.ReadInt32();
                    S.Purse = R.ReadInt32();
                    S.Drop = R.ReadString();
                    S.Paid = R.ReadBoolean();
                    S.Freed = R.ReadBoolean();
                    S.Trade = (LifeSkill)R.ReadInt32();
                    S.Body = Spellcast.Unlisted(S.Name);
                    S.Body.MaxHP = MaxHP;
                    S.Body.CurrentHP = S.HP;
                    S.Body.Position = new Vector3(R.ReadSingle(), R.ReadSingle(), R.ReadSingle());
                    F.Spawns.Add(S);
                }
        
                if (SnapshotFormat >= GateFormat)
                {
                    ReadLocks(R, F);
                }

                if (SnapshotFormat >= FountainFormat)
                {
                    ReadFountains(R, F);
                }

                Run.GiveThemes(F);
                // A room whose file is gone becomes another one with the same use.
                for (int K = 0; K < ListRoomKindPath.Count; K++)
                {
                    F.RoomDetails[K].Kind = F.RoomDetails[K].Theme.GetNamedRoomKind(ListRoomKindPath[K]);
                }

                F.ChooseRoomKinds();
                Run.Floors.Add(F.Index, F);
            }
        
            int Standing = R.ReadInt32();
            for (int I = 0; I < Standing; I++)
            {
                string Id = R.ReadString();
                Run.FloorOf[Id] = R.ReadInt32();
                Run.CellX[Id] = R.ReadInt32();
                Run.CellY[Id] = R.ReadInt32();
                Run.PosX[Id] = R.ReadSingle();
                Run.PosY[Id] = R.ReadSingle();
                Run.Altitude[Id] = R.ReadSingle();
                Run.Facing[Id] = R.ReadSingle();
            }
        
        }
    }
}
