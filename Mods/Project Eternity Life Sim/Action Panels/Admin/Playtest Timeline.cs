using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PlaytestMarker
    {
        internal enum Kinds { Start, Door, Ale, Floor, Seat, Drink, Failure, CheckPassed, CheckFailed }
        internal Kinds Kind;
        internal string PersonKey = "", PersonName = "", Subject = "", Label = "";
        internal Vector3 Point;
        internal int Floor;
        internal double Seconds;

        internal string Description()
        {
            switch (Kind)
            {
                case Kinds.Start:
                    return "Started";

                case Kinds.Door:
                    return "Crossed " + Label;

                case Kinds.Ale:
                    return "Received ale from " + Label;

                case Kinds.Floor:
                    return "Reached floor " + Floor;

                case Kinds.Seat:
                    return "Sat on " + Label + " (floor " + Floor + ")";

                case Kinds.Drink:
                    return "Drank ale";

                case Kinds.CheckPassed:
                    return "Pass / " + Label;

                case Kinds.CheckFailed:
                    return "Fail / " + Label;

                default:
                    return Label;
            }
        }

        internal string CheckLabel()
        {
            switch (Kind)
            {
                case Kinds.Door:
                    return "Cross " + Label;

                case Kinds.Ale:
                    return "One ale from " + Label;

                case Kinds.Seat:
                    return "Different chairs on floor " + Floor;

                default:
                    return "";
            }
        }

        internal void Write(BinaryWriter Writer)
        {
            Writer.Write((byte)Kind);
            Writer.Write(PersonKey);
            Writer.Write(PersonName);
            Writer.Write(Subject);
            Writer.Write(Label);
            PlaytestStop.WritePoint(Writer, Point);
            Writer.Write(Floor);
            Writer.Write(Seconds);
        }

        internal static PlaytestMarker Read(BinaryReader Reader)
        {
            return new PlaytestMarker { Kind = (Kinds)Reader.ReadByte(), PersonKey = Reader.ReadString(), PersonName = Reader.ReadString(), Subject = Reader.ReadString(),
                Label = Reader.ReadString(), Point = PlaytestStop.ReadPoint(Reader), Floor = Reader.ReadInt32(), Seconds = Reader.ReadDouble() };
        }
    }

    internal sealed class PlaytestTimeline
    {
        internal readonly List<PlaytestMarker> ListMarkers;
        internal string Outcome = "";

        internal PlaytestTimeline()
        {
            ListMarkers = new List<PlaytestMarker>();
        }

        internal void Write(BinaryWriter Writer)
        {
            Writer.Write(Outcome);
            Writer.Write(ListMarkers.Count);
            foreach (PlaytestMarker Entry in ListMarkers)
            {
                Entry.Write(Writer);
            }
        }

        internal static PlaytestTimeline Read(BinaryReader Reader)
        {
            PlaytestTimeline Run = new PlaytestTimeline();
            Run.Outcome = Reader.ReadString();
            int Count = Reader.ReadInt32();
            if (Count < 0 || Count > (Reader.BaseStream.Length - Reader.BaseStream.Position) / 29)
            {
                throw new InvalidDataException("Invalid playtest marker count.");
            }
            for (int M = 0; M < Count; M++)
            {
                Run.ListMarkers.Add(PlaytestMarker.Read(Reader));
            }
            return Run;
        }
    }

    internal sealed class PlaytestRecorder
    {
        internal readonly PlaytestTimeline Run;
        readonly Dictionary<PlayerCharacter, Vector3> DicFeet;
        readonly Dictionary<PlayerCharacter, int> DicFloors;
        readonly Dictionary<PlayerCharacter, Dictionary<FurnitureItem, int>> DicDoorSides;
        readonly List<Structure> ListHouses;
        readonly List<PieceGroup> ListGroups;
        double Seconds;

        internal PlaytestRecorder()
        {
            Run = new PlaytestTimeline();
            DicFeet = new Dictionary<PlayerCharacter, Vector3>();
            DicFloors = new Dictionary<PlayerCharacter, int>();
            DicDoorSides = new Dictionary<PlayerCharacter, Dictionary<FurnitureItem, int>>();
            ListHouses = new List<Structure>();
            ListGroups = new List<PieceGroup>();
        }

        static Vector3 WorldFeet(PlayerCharacter Person)
        {
            return ChunkOrigin.ModelWorld(Person.Position, ChunkOrigin.Shift(Person.SharedMapContex.CurrentMapInfo));
        }

        internal void Start(PlayerCharacter Person)
        {
            Vector3 Point = WorldFeet(Person);
            int Floor = ActionPanelLifeCursor.FloorUnder(Person.SharedMapContex.CurrentMapInfo, Person.Position);
            DicFeet.Add(Person, Point);
            DicFloors.Add(Person, Floor);
            DicDoorSides.Add(Person, new Dictionary<FurnitureItem, int>());
            Mark(PlaytestMarker.Kinds.Start, Person, Point, Floor, "", "");
        }

        void Mark(PlaytestMarker.Kinds Kind, PlayerCharacter Person, Vector3 Point, int Floor, string Subject, string Label)
        {
            Run.ListMarkers.Add(new PlaytestMarker { Kind = Kind, PersonKey = PlaytestStart.Key(Person), PersonName = Person.Name, Subject = Subject, Label = Label, Point = Point, Floor = Floor, Seconds = Seconds });
        }

        internal void Handoff(PlayerCharacter Patron, PlayerCharacter Server)
        {
            Mark(PlaytestMarker.Kinds.Ale, Patron, WorldFeet(Patron), DicFloors[Patron], PlaytestStart.Key(Server), Server.Name);
        }

        internal void Drink(PlayerCharacter Patron)
        {
            SeatMotion.Target Place = Patron.Movement.Seating.Chair;
            Mark(PlaytestMarker.Kinds.Drink, Patron, SeatPoint(Place), Place.Furniture.Floor, "", "");
        }

        static Vector3 SeatPoint(SeatMotion.Target Place)
        {
            Vector3 Surface = ChunkOrigin.ModelWorld(Place.Point, ChunkOrigin.Shift(Place.Map));
            CatalogItem Card = BuildCatalog.Find(Place.Furniture.Interaction);
            if (Card != null)
            {
                Surface.Y += Place.Furniture.Height * Card.SeatSurface;
            }
            return Surface;
        }

        internal void Seated(PlayerCharacter Patron)
        {
            SeatMotion.Target Place = Patron.Movement.Seating.Chair;
            Furniture(PlaytestMarker.Kinds.Seat, Patron, Place.Furniture, Place.Map, SeatPoint(Place));
        }

        void Furniture(PlaytestMarker.Kinds Kind, PlayerCharacter Patron, FurnitureItem Piece, MapInfo Map, Vector3 Point)
        {
            PlaytestStop Reference = PlaytestStop.From(Kind.ToString(), Piece, Map, CursorGround.From(Point));
            Reference.BindFurniture(Piece, Map);
            Mark(Kind, Patron, Point, Piece.Floor, Reference.FurnitureId.ToString(), Reference.Label);
        }

        internal void Advance(double Elapsed)
        {
            Seconds += Elapsed;
            // The roster is fixed before the simulation starts.
            foreach (PlayerCharacter Patron in DicFloors.Keys)
            {
                Vector3 Now = WorldFeet(Patron);
                Vector3 Before = DicFeet[Patron];
                if (Now == Before)
                {
                    continue;
                }
                MapInfo Map = Patron.SharedMapContex.CurrentMapInfo;
                Vector3 Local = Patron.Position;
                Vector3 From = CursorGround.From(Before - ChunkOrigin.Shift(Map));
                ListGroups.Clear();
                StructureWorld.Near(Map, Math.Min(From.X, Local.X), Math.Min(From.Y, Local.Y), Math.Max(From.X, Local.X), Math.Max(From.Y, Local.Y), ListHouses, ListGroups);
                foreach (PieceGroup Group in ListGroups)
                {
                    foreach (FurnitureItem Door in Group.Furniture)
                    {
                        if (Door.Kind != BoxKind.DoorLeaf)
                        {
                            continue;
                        }
                        Vector3 First = From - Group.Shift;
                        Vector3 Last = Local - Group.Shift;
                        Door.MapToLocal(First.X, First.Y, out float AlongStart, out float AcrossStart);
                        Door.MapToLocal(Last.X, Last.Y, out float AlongEnd, out float AcrossEnd);
                        int Side = Math.Sign(AcrossStart);
                        Dictionary<FurnitureItem, int> Sides = DicDoorSides[Patron];
                        if (Side == 0)
                        {
                            Sides.TryGetValue(Door, out Side);
                        }
                        if (AcrossEnd == 0f)
                        {
                            if (Door.Open && Side != 0)
                            {
                                Sides[Door] = Side;
                            }
                            else
                            {
                                Sides.Remove(Door);
                            }
                            continue;
                        }
                        Sides.Remove(Door);
                        if (!Door.Open || Side == 0 || Side == Math.Sign(AcrossEnd))
                        {
                            continue;
                        }
                        float Fraction = AcrossStart / (AcrossStart - AcrossEnd);
                        float Along = MathHelper.Lerp(AlongStart, AlongEnd, Fraction);
                        float Height = MathHelper.Lerp(First.Z, Last.Z, Fraction) - Door.Position.Z;
                        if (Math.Abs(Along) <= Door.Width * .5f && Height >= -NavMeshLimits.AgentMaxClimb && Height <= Door.Height)
                        {
                            Furniture(PlaytestMarker.Kinds.Door, Patron, Door, Map, Vector3.Lerp(Before, Now, Fraction));
                        }
                    }
                }
                int Floor = ActionPanelLifeCursor.FloorUnder(Map, Local);
                if (Floor != DicFloors[Patron])
                {
                    Mark(PlaytestMarker.Kinds.Floor, Patron, Now, Floor, "", "");
                    DicFloors[Patron] = Floor;
                }
                DicFeet[Patron] = Now;
            }
        }

        internal void Finish(SavedNpcPlaytest Test, ScenePlaytestResult Result)
        {
            if (Result.Outcome != ScenePlaytestResult.Outcomes.Passed)
            {
                Run.ListMarkers.Add(new PlaytestMarker { Kind = PlaytestMarker.Kinds.Failure, Label = Result.Reason, Point = Result.WorldPoint, Floor = Result.Floor, Seconds = Seconds });
            }
            List<PlaytestStart> ListRoster = new List<PlaytestStart> { Test };
            ListRoster.AddRange(Test.ListPartners);
            foreach (PlaytestMarker Check in Test.ListChecks)
            {
                HashSet<FurnitureItem> Used = new HashSet<FurnitureItem>();
                foreach (PlaytestStart Member in ListRoster)
                {
                    PlaytestMarker Evidence = null;
                    int Receipts = 0;
                    foreach (PlaytestMarker Entry in Run.ListMarkers)
                    {
                        if (Entry.PersonKey != Member.PersonKey || Entry.Kind != Check.Kind)
                        {
                            continue;
                        }
                        Receipts++;
                        if ((Check.Kind == PlaytestMarker.Kinds.Seat && Entry.Floor == Check.Floor) || (Check.Kind != PlaytestMarker.Kinds.Seat && Entry.Subject == Check.Subject))
                        {
                            Evidence = Entry;
                        }
                    }
                    bool Passed = Evidence != null;
                    if (Check.Kind == PlaytestMarker.Kinds.Ale)
                    {
                        Passed &= Receipts == 1;
                    }
                    Vector3 At = Result.WorldPoint;
                    int Floor = Result.Floor;
                    foreach (PlayerCharacter Patron in DicFeet.Keys)
                    {
                        if (PlaytestStart.Key(Patron) != Member.PersonKey)
                        {
                            continue;
                        }
                        At = DicFeet[Patron];
                        Floor = DicFloors[Patron];
                        if (Check.Kind == PlaytestMarker.Kinds.Seat)
                        {
                            SeatMotion.Target Seat = Patron.Movement.Seating.Chair;
                            Passed = Evidence != null && Seat != null && BuildCatalog.Find(Seat.Furniture.Interaction).Seats == 1 && DrinkAleAction.SeatedAt(Patron, Seat.Furniture) && Seat.Furniture.Floor == Check.Floor
                                && Seat.Furniture.PlaytestId.ToString() == Evidence.Subject && Used.Add(Seat.Furniture);
                        }
                        break;
                    }
                    PlaytestMarker Verdict = new PlaytestMarker { Kind = PlaytestMarker.Kinds.CheckPassed, Label = Check.CheckLabel(), PersonKey = Member.PersonKey, PersonName = Member.PersonName,
                        Point = At, Floor = Floor, Seconds = Seconds };
                    if (Passed)
                    {
                        Verdict.Point = Evidence.Point;
                        Verdict.Floor = Evidence.Floor;
                    }
                    else
                    {
                        Verdict.Kind = PlaytestMarker.Kinds.CheckFailed;
                        if (Result.Outcome == ScenePlaytestResult.Outcomes.Passed)
                        {
                            Result.Outcome = ScenePlaytestResult.Outcomes.Failed;
                            Result.WorldPoint = At;
                            Result.Floor = Floor;
                            Result.Reason = Member.PersonName + " failed check: " + Check.CheckLabel();
                        }
                    }
                    Run.ListMarkers.Add(Verdict);
                }
            }
            DicDoorSides.Clear();
            DicFeet.Clear();
            DicFloors.Clear();
            ListGroups.Clear();
            ListHouses.Clear();
            Run.Outcome = Result.Label();
            if (Test.ListRuns.Count == 2)
            {
                Test.ListRuns.RemoveAt(0);
            }
            Test.ListRuns.Add(Run);
        }

    }
}
