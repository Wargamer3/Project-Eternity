using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Web;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the Remote Control commands read from a request: numbers in the query, the character a request names, and the chunk and point
    // its feet offsets start from.
    public static class RemoteQuery
    {
        // The character of that name in an updated chunk; without a name, the character the first player controls, or else the one the Life cursor selected.
        public static PlayerCharacter GetCharacter(NavMapGameManager Manager, string CharacterName)
        {
            foreach (PlayerOverseer ActivePlayer in Manager.ListLocalPlayer)
            {
                if (ActivePlayer == null || ActivePlayer.Session == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(CharacterName) && ActivePlayer.Session.Controlled != null)
                {
                    return ActivePlayer.Session.Controlled;
                }

                if (string.IsNullOrEmpty(CharacterName) && ActivePlayer.Session.LifeSelection != null)
                {
                    return ActivePlayer.Session.LifeSelection;
                }
            }

            foreach (MapInfo ActiveChunk in Manager.UpdatedMaps)
            {
                foreach (PlayerCharacter Resident in ActiveChunk.People)
                {
                    if (Resident.Name == CharacterName)
                    {
                        return Resident;
                    }
                }
            }

            return null;
        }

        public static PlayerCharacter GetControlledCharacter(NavMapGameManager Manager)
        {
            foreach (PlayerOverseer ActivePlayer in Manager.ListLocalPlayer)
            {
                if (ActivePlayer != null && ActivePlayer.Session != null && ActivePlayer.Session.Controlled != null)
                {
                    return ActivePlayer.Session.Controlled;
                }
            }

            return null;
        }

        // The first local player with a session, whose pane shows what a command opens.
        public static PlayerOverseer GetPlayer(NavMapGameManager Manager)
        {
            foreach (PlayerOverseer ActivePlayer in Manager.ListLocalPlayer)
            {
                if (ActivePlayer != null && ActivePlayer.Session != null)
                {
                    return ActivePlayer;
                }
            }

            return null;
        }

        // The first local player's session, which a menu order would come from.
        public static PlaySession GetSession(NavMapGameManager Manager)
        {
            PlayerOverseer FirstPlayer = GetPlayer(Manager);
            if (FirstPlayer == null)
            {
                return null;
            }

            return FirstPlayer.Session;
        }

        // The chunk and position of AnchorCharacter, or else the chunk and chunk-local point of the ground at the center of the first camera.
        public static bool GetAnchor(NavMapGameManager Manager, PlayerCharacter AnchorCharacter, out MapInfo Here, out Vector3 AnchorPosition)
        {
            if (AnchorCharacter != null && AnchorCharacter.SharedMapContex != null && AnchorCharacter.SharedMapContex.CurrentMapInfo != null)
            {
                Here = AnchorCharacter.SharedMapContex.CurrentMapInfo;
                AnchorPosition = AnchorCharacter.Position;
                return true;
            }

            Here = null;
            AnchorPosition = Vector3.Zero;
            foreach (PlayerOverseer ActivePlayer in Manager.ListLocalPlayer)
            {
                if (ActivePlayer == null || ActivePlayer.Camera == null)
                {
                    continue;
                }

                Vector2 PaneCenter = new Vector2(ActivePlayer.Pane.X + ActivePlayer.Pane.Width * .5f, ActivePlayer.Pane.Y + ActivePlayer.Pane.Height * .5f);
                Ray CameraRay;
                float Distance;
                ChunkSurfaceHit Ground;
                if (MapCursor.TryScreenRay(new Viewport(ActivePlayer.Pane), ActivePlayer.Camera.View, ActivePlayer.Camera.Projection, PaneCenter, out CameraRay, out Distance)
                    && ChunkSurfaceQuery.TryRay(Manager.UpdatedMaps, CameraRay, Distance, out Ground) && Ground.Chunk != null)
                {
                    Here = Ground.Chunk;
                    AnchorPosition = CursorGround.From(Ground.LocalPosition);
                    return true;
                }
            }

            return false;
        }

        public static bool IsInsideChunk(MapInfo Here, Vector3 Spot)
        {
            if (Here.MapMapContainer == null || Here.MapMapContainer.SpanX <= 0f || Here.MapMapContainer.SpanY <= 0f)
            {
                return true;
            }

            return Spot.X >= 0f && Spot.Y >= 0f && Spot.X < Here.MapMapContainer.SpanX && Spot.Y < Here.MapMapContainer.SpanY;
        }

        // The loaded chunk under a spot given in the frame of Here, or null past the loaded world. A chunk outside the world, such as a dungeon floor, keeps its own spots.
        public static MapInfo GetChunkUnder(MapInfo Here, Vector3 Spot)
        {
            if (ChunkCross.Maps == null || !ChunkCross.Maps.Contains(Here))
            {
                if (IsInsideChunk(Here, Spot))
                {
                    return Here;
                }

                return null;
            }

            Vector3 Shift = ChunkOrigin.Shift(Here);
            MapInfo SpotChunk = ChunkCross.At(Spot.X + Shift.X, Spot.Y + Shift.Z);
            if (SpotChunk != null && SpotChunk != Here && SpotChunk.Kind == GroundKind.Grid && (SpotChunk.MapMapContainer == null || SpotChunk.MapMapContainer.ActiveMap == null))
            {
                return null;
            }

            return SpotChunk;
        }

        // The chunk's edges in feet from the anchor, the same frame as x and y.
        public static string GetChunkBoundsText(MapInfo Here, Vector3 AnchorPosition)
        {
            float FeetPerUnit = 5f / PracticeMath.ToUnits(5f);
            string Left = (-AnchorPosition.X * FeetPerUnit).ToString("0", CultureInfo.InvariantCulture);
            string Right = ((Here.MapMapContainer.SpanX - AnchorPosition.X) * FeetPerUnit).ToString("0", CultureInfo.InvariantCulture);
            string Back = (-AnchorPosition.Y * FeetPerUnit).ToString("0", CultureInfo.InvariantCulture);
            string Front = ((Here.MapMapContainer.SpanY - AnchorPosition.Y) * FeetPerUnit).ToString("0", CultureInfo.InvariantCulture);
            return "x must stay between " + Left + " and " + Right + " feet, y between " + Back + " and " + Front + " feet.";
        }

        // The point x and y feet from Origin, on the ground of Here at Floor.
        public static Vector3 GetFeetOffsetPoint(MapInfo Here, Vector3 Origin, float OffsetXFeet, float OffsetYFeet, int Floor)
        {
            Vector3 Spot = Origin + new Vector3(PracticeMath.ToUnits(OffsetXFeet), PracticeMath.ToUnits(OffsetYFeet), 0f);
            Spot.Z = HeightField.View(Here, Spot.X, Spot.Y, Floor);
            return Spot;
        }

        // The lines of a request's body, without the empty ones.
        public static List<string> ReadLines(HttpListenerRequest Request)
        {
            List<string> ListLine = new List<string>();
            using StreamReader LineReader = new StreamReader(Request.InputStream, Encoding.UTF8);
            while (!LineReader.EndOfStream)
            {
                string Line = LineReader.ReadLine().Trim();
                if (Line.Length > 0)
                {
                    ListLine.Add(Line);
                }
            }

            return ListLine;
        }

        // The Name=value pairs of a line. False when a part of the line has no name, such as what follows an & written as it is in a text.
        public static bool ParseLine(string Line, out NameValueCollection LineSettings, out string Refusal)
        {
            LineSettings = HttpUtility.ParseQueryString(Line);
            foreach (string SettingName in LineSettings.AllKeys)
            {
                if (SettingName == null)
                {
                    Refusal = "A line is made of Name=value parts with & between them. In a text, write %26 for &.";
                    return false;
                }
            }

            Refusal = string.Empty;
            return true;
        }

        // Three numbers with commas between them.
        public static bool ParseVector(string Text, out Vector3 Value)
        {
            Value = Vector3.Zero;
            string[] ArrayPart = Text.Split(',');
            return ArrayPart.Length == 3 && ParseFloat(ArrayPart[0], 0f, out Value.X) && ParseFloat(ArrayPart[1], 0f, out Value.Y) && ParseFloat(ArrayPart[2], 0f, out Value.Z);
        }

        public static bool ParseFloat(string Text, float DefaultValue, out float Value)
        {
            if (string.IsNullOrEmpty(Text))
            {
                Value = DefaultValue;
                return true;
            }

            return float.TryParse(Text, NumberStyles.Float, CultureInfo.InvariantCulture, out Value);
        }

        public static bool ParseInt(string Text, int DefaultValue, out int Value)
        {
            if (string.IsNullOrEmpty(Text))
            {
                Value = DefaultValue;
                return true;
            }

            return int.TryParse(Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out Value);
        }
    }
}
