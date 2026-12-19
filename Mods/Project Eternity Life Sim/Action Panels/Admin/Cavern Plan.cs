using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A cavern dug from a click: a mouth at the clicked place, a passage walkable down to a chamber under at least a meter of rock,
    // and a chamber of overlapping rooms sharing one flat floor, so its walls and ceiling are uneven. Clicked on a hillside, the
    // passage runs into the hill; on flat ground, it runs away from the camera and goes down. Clicked under rock, such as the end of
    // a tunnel, the chamber is dug there with no passage.
    internal static class CavernPlan
    {
        // The main room is lower than wide, with a flat floor this share of its height under its middle, as every room.
        const float MainHeightShare = .6f;
        const float RoomFloorShare = .7f;
        // Rock kept over the chamber's ceiling: one meter.
        const float CeilingRock = 32f;
        // The steepest the passage floor goes down, tan 35 degrees, under the 45 the paths walk, so the open trench at the mouth stays short.
        const float PassageSlope = .7f;
        // How far apart the ground over a room is sampled, at least the terrain's grid spacing.
        const float GroundStep = 16f;
        // Ground whose normal is less upright than this, about 20 degrees of slope, is a hillside the passage goes straight into.
        const float HillsideNormalY = .94f;
        // How far over the clicked place a point must lie under rock for the click to count as inside a tunnel.
        const float FloorClearance = 4f;
        // The passage is cut in segments shorter than what one cut may span.
        const float SegmentLength = TerrainDigging.MaxLength - 8f;
        // How far past the passage's end the chamber's middle lies, as a share of the radius: inside the main room's flat floor.
        const float ChamberReach = .45f;

        // What to dig, in the world frame: the passage segments from the mouth, then the rooms. View says where the camera looks.
        internal static List<TerrainCut> CreateCuts(ChunkSurfaceHit Hit, float Radius, Matrix View, int Seed)
        {
            List<TerrainCut> ListRoomShape = CreateRoomShapes(Radius, Seed);
            Vector3 Along = GetPassageHeading(Hit, View);
            Vector3 Across = Vector3.Cross(Along, Vector3.Up);
            Vector3 Mouth = Hit.WorldPosition;
            Vector3 Local = Hit.LocalPosition;
            if (RockCover.IsUnderRock(Hit.Chunk, Local.X, Local.Z, Local.Y + FloorClearance))
            {
                return PlaceRooms(ListRoomShape, Mouth, Along, Across);
            }

            // The passage goes on until the floor it reaches leaves room for the chamber and the rock over it.
            float RoomTop = GetRoomTop(ListRoomShape);
            float ShortestPassage = Radius * .5f;
            float PassageLength = ShortestPassage;
            float Drop = 0f;
            for (int S = 0; S < 4; S++)
            {
                List<TerrainCut> ListRoom = PlaceRooms(ListRoomShape, Mouth + Along * (PassageLength + Radius * ChamberReach), Along, Across);
                Drop = Math.Max(0f, Mouth.Y + RoomTop + CeilingRock - GetLowestGround(ListRoom, Mouth.Y));
                float NeededLength = Math.Max(ShortestPassage, Drop / PassageSlope);
                if (NeededLength <= PassageLength + 1f)
                {
                    break;
                }

                PassageLength = NeededLength;
            }

            Drop = Math.Min(Drop, PassageLength * PassageSlope);
            float PassageRadius = MathHelper.Clamp(Radius * .3f, ExcavationBrush.WalkingRadius(), ExcavationBrush.MaxTunnelRadius);
            Vector3 PassageStart = Mouth - Along * PassageRadius * .5f;
            Vector3 PassageEnd = Mouth + Along * PassageLength - Vector3.Up * Drop;
            List<TerrainCut> ListCut = CreatePassage(PassageStart, PassageEnd, PassageRadius);
            Vector3 Middle = Mouth + Along * (PassageLength + Radius * ChamberReach) - Vector3.Up * Drop;
            ListCut.AddRange(PlaceRooms(ListRoomShape, Middle, Along, Across));
            return ListCut;
        }

        // Into the hill on a slope, else away from the camera.
        static Vector3 GetPassageHeading(ChunkSurfaceHit Hit, Matrix View)
        {
            Vector3 Heading = new Vector3(-Hit.Normal.X, 0f, -Hit.Normal.Z);
            if (Hit.Normal.Y < HillsideNormalY && Heading.LengthSquared() > .0001f)
            {
                return Vector3.Normalize(Heading);
            }

            Matrix Eye = Matrix.Invert(View);
            Heading = new Vector3(Eye.Forward.X, 0f, Eye.Forward.Z);
            if (Heading.LengthSquared() < .0001f)
            {
                // Looking straight down, the top of the screen is ahead.
                Heading = new Vector3(Eye.Up.X, 0f, Eye.Up.Z);
            }

            return Vector3.Normalize(Heading);
        }

        // The floor between the two points, walkable, as tunnel segments: each cut's floor slopes evenly between its ends.
        static List<TerrainCut> CreatePassage(Vector3 FloorStart, Vector3 FloorEnd, float PassageRadius)
        {
            List<TerrainCut> ListSegment = new List<TerrainCut>();
            int Segments = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Vector3.Distance(FloorStart, FloorEnd) / SegmentLength)));
            float SegmentCount = Segments;
            TerrainCut Bore = ExcavationBrush.CreateCut(Vector3.Zero, Vector3.Zero, PassageRadius, TerrainStroke.Tunnel);
            Vector3 Lift = Vector3.Up * Bore.GetFloorDepth();
            for (int S = 0; S < Segments; S++)
            {
                Vector3 Start = Vector3.Lerp(FloorStart, FloorEnd, S / SegmentCount) + Lift;
                Vector3 End = Vector3.Lerp(FloorStart, FloorEnd, (S + 1) / SegmentCount) + Lift;
                ListSegment.Add(ExcavationBrush.CreateCut(Start, End, PassageRadius, TerrainStroke.Tunnel));
            }

            return ListSegment;
        }

        // The rooms around the chamber's middle, with their floors at height 0, in a frame where X runs along the passage and Z across.
        // The main room comes first, three quarters of the radius wide; the others bulge out of it in every direction, reaching from
        // about the main room's wall to past the radius, each with its own ceiling height and some stretched.
        static List<TerrainCut> CreateRoomShapes(float Radius, int Seed)
        {
            Random Dice = new Random(Seed);
            List<TerrainCut> ListRoom = new List<TerrainCut>();
            ListRoom.Add(CreateRoom(Vector3.Zero, Vector3.Zero, Radius * .75f, MainHeightShare));
            int Count = 5 + Dice.Next(3);
            for (int R = 0; R < Count; R++)
            {
                float Heading = MathHelper.TwoPi * (R + Dice.NextSingle() * .6f) / Count;
                float Distance = Radius * (.45f + Dice.NextSingle() * .3f);
                float RoomRadius = Radius * (.35f + Dice.NextSingle() * .25f);
                float HeightShare = .45f + Dice.NextSingle() * .3f;
                float StretchHeading = Dice.NextSingle() * MathHelper.TwoPi;
                float Stretch = RoomRadius * Dice.NextSingle() * .3f;
                Vector3 Middle = new Vector3(MathF.Cos(Heading), 0f, MathF.Sin(Heading)) * Distance;
                Vector3 Reach = new Vector3(MathF.Cos(StretchHeading), 0f, MathF.Sin(StretchHeading)) * Stretch;
                ListRoom.Add(CreateRoom(Middle - Reach, Middle + Reach, RoomRadius, HeightShare));
            }

            return ListRoom;
        }

        // A room between two places on its floor.
        static TerrainCut CreateRoom(Vector3 FloorStart, Vector3 FloorEnd, float Radius, float HeightShare)
        {
            TerrainCut Room = new TerrainCut();
            Room.Radius = Radius;
            Room.HeightShare = HeightShare;
            Room.FloorShare = RoomFloorShare;
            Vector3 Lift = Vector3.Up * Room.GetFloorDepth();
            Room.Start = FloorStart + Lift;
            Room.End = FloorEnd + Lift;
            return Room;
        }

        // How high over the floor the highest ceiling reaches.
        static float GetRoomTop(List<TerrainCut> ListRoomShape)
        {
            float Top = 0f;
            foreach (TerrainCut RoomShape in ListRoomShape)
            {
                Top = Math.Max(Top, RoomShape.GetFloorDepth() + RoomShape.GetHeight());
            }

            return Top;
        }

        // The rooms with their floors on Middle's height, turned so the shapes' X runs along Along.
        static List<TerrainCut> PlaceRooms(List<TerrainCut> ListRoomShape, Vector3 Middle, Vector3 Along, Vector3 Across)
        {
            List<TerrainCut> ListRoom = new List<TerrainCut>();
            foreach (TerrainCut RoomShape in ListRoomShape)
            {
                TerrainCut Room = new TerrainCut();
                Room.Radius = RoomShape.Radius;
                Room.HeightShare = RoomShape.HeightShare;
                Room.FloorShare = RoomShape.FloorShare;
                Room.Start = Middle + Along * RoomShape.Start.X + Across * RoomShape.Start.Z + Vector3.Up * RoomShape.Start.Y;
                Room.End = Middle + Along * RoomShape.End.X + Across * RoomShape.End.Z + Vector3.Up * RoomShape.End.Y;
                ListRoom.Add(Room);
            }

            return ListRoom;
        }

        // The lowest loaded ground over the rooms, or Unloaded where none of it is loaded.
        static float GetLowestGround(List<TerrainCut> ListRoom, float Unloaded)
        {
            float Lowest = float.MaxValue;
            foreach (TerrainCut Room in ListRoom)
            {
                Vector3 Middle = (Room.Start + Room.End) * .5f;
                float Reach = Room.Radius + Vector3.Distance(Room.Start, Room.End) * .5f;
                float Step = Math.Max(GroundStep, Reach / 6f);
                for (float Z = -Reach; Z <= Reach; Z += Step)
                {
                    for (float X = -Reach; X <= Reach; X += Step)
                    {
                        if (X * X + Z * Z > Reach * Reach)
                        {
                            continue;
                        }

                        MapInfo Chunk = ChunkCross.At(Middle.X + X, Middle.Z + Z);
                        if (Chunk == null || Chunk.Heights == null)
                        {
                            continue;
                        }

                        float Height;
                        float SlopeX;
                        float SlopeZ;
                        if (Chunk.Heights.Sample(Middle.X + X - Chunk.MapMapContainer.OffsetX, Middle.Z + Z - Chunk.MapMapContainer.OffsetY, out Height, out SlopeX, out SlopeZ))
                        {
                            Lowest = Math.Min(Lowest, Height);
                        }
                    }
                }
            }

            if (Lowest == float.MaxValue)
            {
                return Unloaded;
            }

            return Lowest;
        }
    }
}
