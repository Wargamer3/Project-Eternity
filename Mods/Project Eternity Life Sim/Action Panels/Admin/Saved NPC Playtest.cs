using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PlaytestStop
    {
        internal string Role;
        internal string Label;
        internal int ChunkX, ChunkZ, House;
        internal Vector3 Position, First, Last;
        internal Guid FurnitureId;

        internal static PlaytestStop From(string Role, PlacedPiece Piece, MapInfo Map, Vector3 WorldFeet)
        {
            PlaytestStop Stop = new PlaytestStop();
            Stop.Role = Role;
            Stop.Label = Piece.Interaction ?? Path.GetFileNameWithoutExtension(Piece.Model) ?? Role;
            Stop.SetPosition(Piece, Map);
            Stop.First = Stop.Last = WorldFeet;
            return Stop;
        }

        internal void SetPosition(PlacedPiece Piece, MapInfo Map)
        {
            Position = Piece.Position;
            House = -1;
            ChunkX = Map.ChunkX;
            ChunkZ = Map.ChunkZ;
            if (Piece.Structure != null)
            {
                House = Piece.Structure.Id;
                Vector3 At = ChunkOrigin.PieceToChunk(Map, Piece, Piece.Position) + CursorGround.From(ChunkOrigin.Shift(Map));
                ChunkX = (int)Math.Floor(At.X / WorldStream.Slot.ChunkSize);
                ChunkZ = (int)Math.Floor(At.Y / WorldStream.Slot.ChunkSize);
            }
        }

        internal Vector3 Location(MapInfo Map)
        {
            if (House != -1)
            {
                foreach (Structure Home in WorldStream.Structures.Structures)
                {
                    if (Home.Id == House)
                    {
                        return new Vector3((float)Home.OriginX + Position.X, Position.Z, (float)Home.OriginY + Position.Y);
                    }
                }
            }
            return ChunkOrigin.ModelWorld(Position, ChunkOrigin.Shift(Map));
        }

        internal void BindFurniture(FurnitureItem Item, MapInfo Map)
        {
            if (Item.PlaytestId == Guid.Empty)
            {
                Item.PlaytestId = Guid.NewGuid();
                Item.Moved();
                if (Item.Structure == null)
                {
                    WorldStream.QueueChunkSave(Map);
                }
            }
            FurnitureId = Item.PlaytestId;
        }

        internal PlacedPiece Resolve(MapInfo Map)
        {
            if (FurnitureId != Guid.Empty)
            {
                return FindFurniture(Map);
            }
            IList<BuildingItem> Buildings = Map.LooseBuildings;
            if (House != -1)
            {
                Structure Owner = FindHouse();
                if (Owner == null)
                {
                    return null;
                }
                Buildings = Owner.Buildings;
            }
            foreach (BuildingItem Item in Buildings)
            {
                if (Item.Interaction == Label && Vector3.DistanceSquared(Item.Position, Position) < .01f)
                {
                    return Item;
                }
            }
            return null;
        }

        // The bound furniture piece, in the chunk's loose furniture or in its house.
        internal FurnitureItem FindFurniture(MapInfo Map)
        {
            IList<FurnitureItem> Furniture = Map.LooseFurniture;
            if (House != -1)
            {
                Structure Owner = FindHouse();
                if (Owner == null)
                {
                    return null;
                }
                Furniture = Owner.Furniture;
            }
            foreach (FurnitureItem Item in Furniture)
            {
                if (Item.PlaytestId == FurnitureId)
                {
                    return Item;
                }
            }
            return null;
        }

        // The house the stop is in, with its pieces loaded.
        Structure FindHouse()
        {
            foreach (Structure Home in WorldStream.Structures.Structures)
            {
                if (Home.Id == House)
                {
                    StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, Home);
                    return Home;
                }
            }
            return null;
        }

        internal static Vector3 ReadPoint(BinaryReader R)
        {
            return new Vector3(R.ReadSingle(), R.ReadSingle(), R.ReadSingle());
        }

        internal static void WritePoint(BinaryWriter W, Vector3 P)
        {
            W.Write(P.X);
            W.Write(P.Y);
            W.Write(P.Z);
        }

        internal void Write(BinaryWriter W)
        {
            W.Write(Role);
            W.Write(Label);
            W.Write(ChunkX);
            W.Write(ChunkZ);
            W.Write(House);
            W.Write(FurnitureId.ToByteArray());
            WritePoint(W, Position);
            WritePoint(W, First);
            WritePoint(W, Last);
        }

        internal static PlaytestStop Read(BinaryReader R)
        {
            return new PlaytestStop { Role = R.ReadString(), Label = R.ReadString(), ChunkX = R.ReadInt32(),
                ChunkZ = R.ReadInt32(), House = R.ReadInt32(), FurnitureId = new Guid(R.ReadBytes(16)),
                Position = ReadPoint(R), First = ReadPoint(R), Last = ReadPoint(R) };
        }
    }

    internal class PlaytestStart
    {
        internal string PersonKey, PersonName;
        internal int StartX, StartZ;
        internal Vector3 Feet;

        internal void WriteStart(BinaryWriter Writer)
        {
            Writer.Write(PersonKey);
            Writer.Write(PersonName);
            Writer.Write(StartX);
            Writer.Write(StartZ);
            PlaytestStop.WritePoint(Writer, Feet);
        }

        internal void ReadStart(BinaryReader Reader)
        {
            PersonKey = Reader.ReadString();
            PersonName = Reader.ReadString();
            StartX = Reader.ReadInt32();
            StartZ = Reader.ReadInt32();
            Feet = PlaytestStop.ReadPoint(Reader);
        }

        internal static string Key(PlayerCharacter Person)
        {
            if (!string.IsNullOrEmpty(Person.TownPersonId))
            {
                return "town/" + Person.TownPersonId;
            }
            if (Person.CharacterSaveId != Guid.Empty)
            {
                return "character/" + Person.CharacterSaveId;
            }
            return string.Empty;
        }

        internal PlayerCharacter FindPerson(NavMapGameManager Manager)
        {
            foreach (MapInfo Map in WorldStream.ByCoord.Values)
            {
                foreach (PlayerCharacter Person in Map.People)
                {
                    if (Key(Person) == PersonKey)
                    {
                        return Person;
                    }
                }
            }
            if (PersonKey.StartsWith("town/", StringComparison.Ordinal) && TownLife.Book != null)
            {
                TownPerson Resident = TownLife.Book.Find(PersonKey.Substring(5));
                if (Resident != null)
                {
                    return TownLife.BodyForPlacement(Manager, Resident);
                }
            }
            return null;
        }

    }

    internal sealed class SavedNpcPlaytest : PlaytestStart
    {
        internal string Name;
        internal readonly List<PlaytestTimeline> ListRuns;
        internal readonly List<PlaytestMarker> ListChecks;

        internal SavedNpcPlaytest()
        {
            ListRuns = new List<PlaytestTimeline>(2);
            ListChecks = new List<PlaytestMarker>(3);
        }

        internal List<PlaytestStart> ListPartners = new List<PlaytestStart>();
        internal PlaytestStop Goal;
        internal List<PlaytestStep> ListSteps;
        internal void RenameFurniture(FurnitureItem Piece)
        {
            void Rename(PlaytestStop Stop)
            {
                if (Stop != null && Stop.FurnitureId == Piece.PlaytestId)
                {
                    Stop.Label = Piece.Interaction;
                }
            }
            Rename(Goal);
            foreach (PlaytestStop Stop in Stops)
            {
                Rename(Stop);
            }
            if (ListSteps != null)
            {
                foreach (PlaytestStep Step in ListSteps)
                {
                    Rename(Step.Target);
                }
            }
        }

        internal void MoveFurniture(FurnitureItem Piece, MapInfo Map)
        {
            void MoveStop(PlaytestStop Stop)
            {
                if (Stop != null && Stop.FurnitureId == Piece.PlaytestId)
                {
                    Stop.SetPosition(Piece, Map);
                }
            }
            MoveStop(Goal);
            foreach (PlaytestStop Stop in Stops)
            {
                MoveStop(Stop);
            }
            if (ListSteps != null)
            {
                foreach (PlaytestStep Step in ListSteps)
                {
                    MoveStop(Step.Target);
                }
            }
        }

        internal bool UsesStructure(Structure Building, float ChunkSize)
        {
            int SeatHouse = Goal.House;
            foreach (PlaytestStep Step in ListSteps)
            {
                if (Step.Target != null)
                {
                    if (Step.Target.House == Building.Id)
                    {
                        return true;
                    }
                    if (Step.Kind == PlaytestStep.Kinds.Walk && OnFloor(Building, ChunkSize, Step.Target.ChunkX, Step.Target.ChunkZ, Step.Target.Position))
                    {
                        return true;
                    }
                    if (Step.Kind == PlaytestStep.Kinds.Order || Step.Kind == PlaytestStep.Kinds.Sit)
                    {
                        SeatHouse = Step.Target.House;
                    }
                }
                else if (Step.Kind == PlaytestStep.Kinds.Sit)
                {
                    if (SeatHouse == -1)
                    {
                        SeatHouse = Goal.House;
                    }
                    if (SeatHouse == Building.Id)
                    {
                        return true;
                    }
                }
            }
            if (UsesRecordedSeatRoute())
            {
                foreach (PlaytestStop Stop in Stops)
                {
                    if (Stop.House == Building.Id)
                    {
                        return true;
                    }
                }
            }
            if (OnFloor(Building, ChunkSize, StartX, StartZ, Feet))
            {
                return true;
            }
            foreach (PlaytestStart Partner in ListPartners)
            {
                if (OnFloor(Building, ChunkSize, Partner.StartX, Partner.StartZ, Partner.Feet))
                {
                    return true;
                }
            }
            return false;
        }

        static bool OnFloor(Structure Building, float ChunkSize, int ChunkX, int ChunkZ, Vector3 Point)
        {
            float X = ChunkX * ChunkSize + Point.X;
            float Y = ChunkZ * ChunkSize + Point.Y;
            BoundingBox Bounds = Building.Bounds;
            if (X < Bounds.Min.X || Y < Bounds.Min.Y || X > Bounds.Max.X || Y > Bounds.Max.Y)
            {
                return false;
            }
            X -= (float)Building.OriginX;
            Y -= (float)Building.OriginY;
            float Margin = NavMeshLimits.CellHeight + PhysicsManager.CharacterMargin;
            foreach (BuildingItem Piece in Building.Buildings)
            {
                if (Piece.WalkTriangleCount() > 0 && Math.Abs(Point.Z - Piece.WalkHeightAt(X, Y)) <= Margin)
                {
                    return true;
                }
                foreach (BoxVolume Surface in Piece.FloorSurfaces())
                {
                    if (Surface.FootprintContains(X, Y) && Math.Abs(Point.Z - Surface.Position.Z - Surface.Height) <= Margin)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        internal bool UsesRecordedSeatRoute()
        {
            if (ListPartners.Count > 0 || Goal.Role != "Sit" || ListSteps.Count != 1)
            {
                return false;
            }
            PlaytestStep Step = ListSteps[0];
            return Step.Kind == PlaytestStep.Kinds.Sit && Step.Seat == PlaytestStep.Seats.Chair && Step.Target != null && Step.Target.FurnitureId == Goal.FurnitureId;
        }
        internal readonly List<PlaytestStop> Stops = new List<PlaytestStop>();
        // The clock and weather the test replays in. A weather preset of -1 keeps the world's own weather.
        public float StartHour = 12f;
        public int StartDay;
        public int WeatherPreset = -1;

        // The seed of the random rolls the test replays with, taken from its name, leader and start so every run of the same test
        // rolls the same way. FNV-1a, because string hashes change between runs of the game.
        public int GetRandomSeed()
        {
            string Identity = Name + "|" + PersonKey + "|" + StartX + "," + StartZ;
            uint Hash = 2166136261u;
            foreach (char Letter in Identity)
            {
                Hash ^= Letter;
                Hash *= 16777619u;
            }
            return Convert.ToInt32(Hash & 0x7FFFFFFFu);
        }

        public void CapturePeriod(WorldClock Clock)
        {
            StartHour = Convert.ToSingle(Clock.Hour);
            StartDay = Clock.Day;
            WeatherPreset = -1;
            if (Clock.PlaytestWeather != null)
            {
                WeatherPreset = WorldWeather.IndexOf(Clock.PlaytestWeather);
            }
            else if (Clock.Weather != null && Clock.Weather.Override != null)
            {
                WeatherPreset = WorldWeather.IndexOf(Clock.Weather.Override);
            }
        }

        public void CopyPeriod(SavedNpcPlaytest Source)
        {
            StartHour = Source.StartHour;
            StartDay = Source.StartDay;
            WeatherPreset = Source.WeatherPreset;
        }

        public static string GetWeatherLabel(int Preset)
        {
            if (Preset < 0)
            {
                return "World weather";
            }
            return WorldWeather.ArrayNames[Preset];
        }

        internal void Write(BinaryWriter W)
        {
            W.Write(Name);
            WriteStart(W);
            Goal.Write(W);
            W.Write(Stops.Count);
            foreach (PlaytestStop Stop in Stops)
            {
                Stop.Write(W);
            }
            W.Write(ListSteps.Count);
            foreach (PlaytestStep Step in ListSteps)
            {
                Step.Write(W);
            }
            W.Write(ListPartners.Count);
            foreach (PlaytestStart Partner in ListPartners)
            {
                Partner.WriteStart(W);
            }
            W.Write(Convert.ToByte(ListChecks.Count));
            foreach (PlaytestMarker Check in ListChecks)
            {
                Check.Write(W);
            }
            W.Write(Convert.ToByte(ListRuns.Count));
            foreach (PlaytestTimeline Run in ListRuns)
            {
                Run.Write(W);
            }
            W.Write(StartHour);
            W.Write(StartDay);
            W.Write(WeatherPreset);
        }

        internal static SavedNpcPlaytest Read(BinaryReader R, int Version)
        {
            SavedNpcPlaytest Test = new SavedNpcPlaytest { Name = R.ReadString() };
            Test.ReadStart(R);
            Test.Goal = PlaytestStop.Read(R);
            int Count = R.ReadInt32();
            for (int I = 0; I < Count; I++)
            {
                Test.Stops.Add(PlaytestStop.Read(R));
            }
            if (Version >= 13)
            {
                Test.ListSteps = new List<PlaytestStep>();
                int StepCount = R.ReadInt32();
                if (StepCount < 0)
                {
                    throw new InvalidDataException("Invalid playtest step count.");
                }
                for (int S = 0; S < StepCount; S++)
                {
                    Test.ListSteps.Add(PlaytestStep.Read(R));
                }
            }
            else
            {
                Test.ListSteps = PlaytestStep.ForGoal(Test.Goal);
            }
            if (Version >= 14)
            {
                int Partners = R.ReadInt32();
                if (Partners < 0 || Partners > (R.BaseStream.Length - R.BaseStream.Position) / 22)
                {
                    throw new InvalidDataException("Invalid playtest participant count.");
                }
                for (int P = 0; P < Partners; P++)
                {
                    PlaytestStart Partner = new PlaytestStart();
                    Partner.ReadStart(R);
                    Test.ListPartners.Add(Partner);
                }
            }
            if (Version >= 15)
            {
                int Checks = R.ReadByte();
                if (Checks > 3)
                {
                    throw new InvalidDataException("Invalid playtest check count.");
                }
                for (int C = 0; C < Checks; C++)
                {
                    Test.ListChecks.Add(PlaytestMarker.Read(R));
                }
                int Runs = R.ReadByte();
                if (Runs > 2)
                {
                    throw new InvalidDataException("Invalid playtest history count.");
                }
                for (int H = 0; H < Runs; H++)
                {
                    Test.ListRuns.Add(PlaytestTimeline.Read(R));
                }
            }
            if (Version >= 18)
            {
                Test.StartHour = R.ReadSingle();
                Test.StartDay = R.ReadInt32();
                Test.WeatherPreset = R.ReadInt32();
            }
            return Test;
        }
    }

    internal sealed class LivePlaytestStop
    {
        internal PlaytestStop Saved;
        internal PlacedPiece Piece;
        internal MapInfo Map;
        internal bool Entered, Passed;

        internal void Observe(Vector3 WorldFeet, AutomatedAction Step)
        {
            if (Passed)
            {
                return;
            }
            if (Piece is FurnitureItem Door)
            {
                if (Saved.Role == "Open")
                {
                    if (Step is SwingBuiltDoorAction Swing && Swing.FurnitureTarget == Door)
                    {
                        Entered = true;
                    }
                    Passed = Entered && Door.Open;
                }
                else
                {
                    Vector3 DoorAt = ChunkOrigin.PieceToChunk(Map, Door, Door.Position) + CursorGround.From(ChunkOrigin.Shift(Map));
                    Vector3 Local = WorldFeet - DoorAt + Door.Position;
                    Door.MapToLocal(Local.X, Local.Y, out float Along, out float Across);
                    Passed = Door.Open && Math.Abs(Along) <= Door.Width * .5f && Math.Abs(Across) <= PhysicsManager.CharacterRadius
                        && Local.Z >= Door.Position.Z - NavMeshLimits.AgentMaxClimb && Local.Z <= Door.Position.Z + Door.Height;
                }
                return;
            }
            BuildingItem Surface = (BuildingItem)Piece;
            Vector3 Origin = CursorGround.From(ChunkOrigin.Shift(Map)) + ChunkOrigin.PieceToChunk(Map, Surface, Surface.Position) - Surface.Position;
            Vector3 Feet = WorldFeet - Origin;
            if (Math.Abs(Feet.Z - Surface.WalkHeightAt(Feet.X, Feet.Y)) > NavMeshLimits.AgentMaxClimb)
            {
                return;
            }
            Vector3 Axis = Saved.Last - Saved.First;
            float Length = Axis.LengthSquared();
            if (Length < 1f)
            {
                Passed = true;
                return;
            }
            float Fraction = Vector3.Dot(WorldFeet - Saved.First, Axis) / Length;
            Entered |= Fraction <= .30f;
            Passed = Entered && Fraction >= .70f;
        }
    }
}
