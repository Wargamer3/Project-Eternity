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
        const int Format = 6;
        // The first one with what each room is like.
        const int RoomKindFormat = 2;
        // The first one with the style of the dungeon.
        const int StyleFormat = 3;
        // The first one with the gates and their keys.
        const int GateFormat = 4;
        // The first one with the fountains.
        const int FountainFormat = 5;
        // The first one without what only the floors that did not stand in the world needed: the tiles, the models, and where everyone was.
        const int WorldFormat = 6;

        public static byte[] Write(DungeonRun Run)
        {
            using MemoryStream Stream = new MemoryStream();
            using BinaryWriter W = new BinaryWriter(Stream);
            W.Write(Format);
            W.Write(Run.Style.Name);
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
                        W.Write(C.RoomId);
                        W.Write(C.Reserved);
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
                }

                WriteLocks(F, W);
                WriteFountains(F, W);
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

        // Each room is like what stands in it, or like it was drawn. A room whose file is gone becomes another one with the same use.
        static void GiveThemes(DungeonRun Run, DungeonFloor Floor, List<string> ListRoomKindPath)
        {
            for (int R = 0; R < Floor.RoomDetails.Count; R++)
            {
                DungeonRoom Room = Floor.RoomDetails[R];
                if (Run.Drawing != null)
                {
                    Room.Theme = Run.Drawing.ListFloor[Floor.Index].ListRoom[R].Theme;
                }
                else if (R < ListRoomKindPath.Count)
                {
                    Room.Theme = DungeonTheme.GetThemeOf(ListRoomKindPath[R]);
                }
                else
                {
                    Room.Theme = Run.Style.GetFloorThemes(Run.Seed, Floor.Index)[0];
                }

                if (R < ListRoomKindPath.Count)
                {
                    Room.Kind = Room.Theme.GetNamedRoomKind(ListRoomKindPath[R]);
                }
            }
        }

        public static void Read(byte[] Data, DungeonRun Run)
        {
            using BinaryReader R = new BinaryReader(new MemoryStream(Data, false));
            int SnapshotFormat = R.ReadInt32();
            Run.Style = DungeonStyle.GetNamedStyle(DungeonTheme.GetFormerTheme(Run.Seed).Name);
            if (SnapshotFormat >= StyleFormat)
            {
                Run.Style = DungeonStyle.GetNamedStyle(R.ReadString());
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
                        DungeonCell C = new DungeonCell { X = I % F.Width, Y = I / F.Width, Role = (DungeonRole)R.ReadByte(), Height = R.ReadInt32() };
                        if (SnapshotFormat < WorldFormat)
                        {
                            // The model, the module and the turn of its tile.
                            R.ReadString();
                            R.ReadBytes(2 * sizeof(int));
                        }

                        C.RoomId = R.ReadInt32();
                        C.Reserved = R.ReadBoolean();
                        if (SnapshotFormat < WorldFormat)
                        {
                            // What its four sides joined.
                            R.ReadBytes(4 * sizeof(int));
                        }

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
                    DungeonSpawn S = new DungeonSpawn { X = R.ReadInt32(), Y = R.ReadInt32(), Kind = (DungeonPersonKind)R.ReadByte(), Name = R.ReadString() };
                    if (SnapshotFormat < WorldFormat)
                    {
                        R.ReadString();
                    }

                    S.HP = R.ReadInt32();
                    int MaxHP = R.ReadInt32();
                    S.Purse = R.ReadInt32();
                    S.Drop = R.ReadString();
                    S.Paid = R.ReadBoolean();
                    S.Freed = R.ReadBoolean();
                    S.Trade = (LifeSkill)R.ReadInt32();
                    S.Body = Spellcast.Unlisted(S.Name);
                    S.Body.MaxHP = MaxHP;
                    S.Body.CurrentHP = S.HP;
                    if (SnapshotFormat < WorldFormat)
                    {
                        R.ReadBytes(3 * sizeof(float));
                    }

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

                GiveThemes(Run, F, ListRoomKindPath);
                F.ChooseRoomKinds();
                Run.Floors.Add(F.Index, F);
            }
        
        }
    }
}
