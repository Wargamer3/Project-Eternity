using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The buildings of the world for the Remote Control: who works there, who is inside and where everything stands, in the coordinates of a scene that plays
    // in that building.
    public static class RemoteBuildingCommands
    {
        private const string BuildingKey = "building";
        private const string AreaKey = "area";

        // search=<words of the name>
        public static string GetBuildingList(NameValueCollection Query)
        {
            string SearchedText = Query["search"];
            StringBuilder Report = new StringBuilder();
            foreach (BuildingZone ListedLot in WorldStream.Lots.Lots)
            {
                if (SearchedText != null && !ListedLot.Name.Contains(SearchedText, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Report.Append(ListedLot.Id + "  " + ListedLot.Name);
                if (IsLoaded(ListedLot))
                {
                    Report.Append(", loaded");
                }

                foreach (TownPerson Worker in GetWorkers(ListedLot))
                {
                    Report.Append(", " + TownPerson.GetJobName(Worker.Job) + " " + Worker.Name);
                }

                Report.AppendLine();
            }

            return Report.ToString();
        }

        // building=<name or id>, or without it the one around the controlled or selected character, or around the ground at the center of the camera.
        public static string GetBuildingReport(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            StatusCode = 400;
            string Refusal;
            BuildingZone Lot = GetLot(Manager, Query[BuildingKey], out Refusal);
            if (Lot == null)
            {
                return Refusal;
            }

            StatusCode = 200;
            StringBuilder Report = new StringBuilder();
            Report.AppendLine(Lot.Name + ", building " + Lot.Id + ", at " + FormatNumber(Lot.OriginX) + " " + FormatNumber(Lot.OriginY) + " in the world");
            Report.AppendLine("Positions are X,Y,Z from the building, as its scenes count them: Y is the height over its ground floor, 32 is a meter. Facing is a rotation around Y in degrees: "
                + "0 looks to +Z, 90 to +X.");
            foreach (LotRect LotPart in Lot.Rects)
            {
                float MinX;
                float MinZ;
                float MaxX;
                float MaxZ;
                LotPart.Bounds(out MinX, out MinZ, out MaxX, out MaxZ);
                Report.AppendLine("Ground: X " + FormatNumber(MinX) + " to " + FormatNumber(MaxX) + ", Z " + FormatNumber(MinZ) + " to " + FormatNumber(MaxZ));
            }

            if (Lot.Door != Vector3.Zero)
            {
                Report.AppendLine("Door: " + FormatPosition(Lot.Door.X, Lot.Door.Z - Lot.Level, Lot.Door.Y));
            }

            WriteWorkers(Report, Lot);
            if (!IsLoaded(Lot))
            {
                Report.AppendLine("It isn't loaded: go closer for its people and furniture.");
                return Report.ToString();
            }

            WritePeople(Report, Lot);
            WriteFurniture(Report, Lot);
            return Report.ToString();
        }

        private static void WriteWorkers(StringBuilder Report, BuildingZone Lot)
        {
            Report.AppendLine("Workers, by the name a scene calls whoever is on duty:");
            foreach (TownPerson Worker in GetWorkers(Lot))
            {
                Report.Append("  " + TownPerson.GetJobName(Worker.Job) + ": " + Worker.Name + ", " + Worker.GetShiftLabel());
                PlayerCharacter WorkerOnDuty = WorkSchedule.FindWorkerOnDuty(Worker.Job, Lot);
                if (WorkerOnDuty != null && WorkSchedule.GetPerson(WorkerOnDuty) == Worker)
                {
                    Report.Append(", on duty");
                }

                Vector3 WorldPost;
                if (WorkSchedule.GetPost(Worker, Lot, out WorldPost))
                {
                    Report.Append(", post at " + FormatPosition(WorldPost.X - Lot.OriginX, WorldPost.Z - Lot.Level, WorldPost.Y - Lot.OriginY));
                }

                Report.AppendLine();
            }
        }

        private static List<TownPerson> GetWorkers(BuildingZone Lot)
        {
            List<TownPerson> ListWorker = new List<TownPerson>();
            foreach (TownPerson Resident in TownLife.Book.People)
            {
                if (Resident.HasJob() && Resident.WorkLotId == Lot.Id)
                {
                    ListWorker.Add(Resident);
                }
            }

            return ListWorker;
        }

        private static void WritePeople(StringBuilder Report, BuildingZone Lot)
        {
            Report.AppendLine("People inside:");
            SceneAnchor Anchor = SceneAnchor.FromLot(Lot);
            foreach (ZoneFootprint Footprint in Lot.Footprints)
            {
                foreach (PlayerCharacter Visitor in Footprint.Chunk.People)
                {
                    if (!Lot.Contains(Footprint.Chunk, Visitor.Position.X, Visitor.Position.Y))
                    {
                        continue;
                    }

                    Vector3 ScenePosition = Anchor.GetScenePosition(Visitor);
                    // Physics keeps a character over its feet.
                    float FeetHeight = Visitor.Rendering.GetBodyWorld(Vector3.Zero).Translation.Y - Lot.Level;
                    Vector3 Forward = Visitor.RotationMatrix.Backward;
                    double Facing = MathHelper.ToDegrees(Convert.ToSingle(Math.Atan2(Forward.X, Forward.Z)));
                    Report.Append("  " + Visitor.Name + " at " + FormatPosition(ScenePosition.X, FeetHeight, ScenePosition.Z) + ", facing " + FormatNumber(Facing));
                    TownPerson VisitorPerson = WorkSchedule.GetPerson(Visitor);
                    if (VisitorPerson != null)
                    {
                        Report.Append(", " + WorkSchedule.GetDutyLabel(VisitorPerson, WorkSchedule.GetHour(Visitor)));
                    }

                    Report.AppendLine();
                }
            }
        }

        private static void WriteFurniture(StringBuilder Report, BuildingZone Lot)
        {
            if (Lot.Structure == null)
            {
                return;
            }

            Report.AppendLine("Furniture, with its angle, then its size across, along and up, and its floor over the ground one:");
            foreach (FurnitureItem Piece in Lot.Structure.Furniture)
            {
                double PieceX = Lot.Structure.OriginX + Piece.Position.X - Lot.OriginX;
                double PieceZ = Lot.Structure.OriginY + Piece.Position.Y - Lot.OriginY;
                Report.AppendLine("  " + Piece.Interaction + " at " + FormatPosition(PieceX, Piece.Position.Z - Lot.Level, PieceZ) + ", angle " + FormatNumber(MathHelper.ToDegrees(Piece.Angle))
                    + ", " + FormatNumber(Piece.Width) + " x " + FormatNumber(Piece.Length) + " x " + FormatNumber(Piece.Height) + ", floor " + Piece.Floor);
            }
        }

        // Where a request plays a scene: building=<name or id> or area=<name>, or the building around the character or the camera. Lot is null for an area outside
        // of any building.
        public static bool GetScenePlace(NavMapGameManager Manager, NameValueCollection Query, out BuildingZone Lot, out SceneAnchor Anchor, out string Refusal)
        {
            Anchor = null;
            string AreaName = Query[AreaKey];
            if (AreaName != null)
            {
                Lot = null;
                Refusal = "There is no area named " + AreaName + ".";
                WorldArea Area = WorldStream.Slot.Logic.GetArea(AreaName);
                if (Area == null)
                {
                    return false;
                }

                Vector2 AreaCenter = Area.GetCenter();
                Lot = WorldStream.Lots.At(AreaCenter.X, AreaCenter.Y);
                Anchor = SceneAnchor.FromArea(Area);
                Refusal = string.Empty;
                return true;
            }

            Lot = GetLot(Manager, Query[BuildingKey], out Refusal);
            if (Lot == null)
            {
                return false;
            }

            if (!IsLoaded(Lot))
            {
                Refusal = Lot.Name + " isn't loaded: go closer.";
                return false;
            }

            Anchor = SceneAnchor.FromLot(Lot);
            return true;
        }

        // Null with a refusal when no building has that name or id, or several do.
        public static BuildingZone GetLot(NavMapGameManager Manager, string NameOrId, out string Refusal)
        {
            Refusal = string.Empty;
            if (string.IsNullOrEmpty(NameOrId))
            {
                return GetLotAround(Manager, out Refusal);
            }

            BuildingZone NamedLot = null;
            foreach (BuildingZone KnownLot in WorldStream.Lots.Lots)
            {
                if (KnownLot.Id.ToString() == NameOrId)
                {
                    return KnownLot;
                }

                if (string.Equals(KnownLot.Name, NameOrId, StringComparison.OrdinalIgnoreCase))
                {
                    if (NamedLot != null)
                    {
                        Refusal = "Several buildings are named " + NameOrId + ". Give the id: GET /buildings?search= lists them.";
                        return null;
                    }

                    NamedLot = KnownLot;
                }
            }

            if (NamedLot == null)
            {
                Refusal = "There is no building named " + NameOrId + ". GET /buildings lists them.";
            }

            return NamedLot;
        }

        // The building around the controlled or selected character, or around the ground at the center of the camera. Null with a refusal without one.
        public static BuildingZone GetLotAround(NavMapGameManager Manager, out string Refusal)
        {
            Refusal = "Nobody is selected and the center of the camera shows no ground. Name the building.";
            MapInfo Here;
            Vector3 AnchorPosition;
            if (!RemoteQuery.GetAnchor(Manager, RemoteQuery.GetCharacter(Manager, null), out Here, out AnchorPosition))
            {
                return null;
            }

            Refusal = string.Empty;
            BuildingZone Lot = BuildingZones.At(Here, AnchorPosition.X, AnchorPosition.Y);
            if (Lot == null)
            {
                Refusal = "There is no building here. Name one: GET /buildings lists them.";
            }

            return Lot;
        }

        public static bool IsLoaded(BuildingZone Lot)
        {
            MapInfo OriginChunk = ChunkCross.At(Convert.ToSingle(Lot.OriginX), Convert.ToSingle(Lot.OriginY));
            return OriginChunk != null && OriginChunk.BodyReady;
        }

        private static string FormatPosition(double X, double Y, double Z)
        {
            return FormatNumber(X) + "," + FormatNumber(Y) + "," + FormatNumber(Z);
        }

        private static string FormatNumber(double Value)
        {
            return Value.ToString("0.#", CultureInfo.InvariantCulture);
        }
    }
}
