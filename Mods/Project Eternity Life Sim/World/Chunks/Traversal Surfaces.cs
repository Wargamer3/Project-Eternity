using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class TraversalSurfaces
    {
        public static bool Pick(IList<MapInfo> ListChunk, Ray Ray, float Reach, bool IncludeWaterfalls, out ChunkSurfaceHit Hit)
        {
            bool Found = ChunkSurfaceQuery.TryRay(ListChunk, Ray, Reach, out Hit);
            if (Found)
            {
                Reach = Hit.Distance;
            }
            if (ChunkSolidQuery.TryRay(ListChunk, Ray, Reach, int.MaxValue, out ChunkSurfaceHit Solid))
            {
                Hit = Solid;
                Reach = Hit.Distance;
                Found = true;
            }
            if (IncludeWaterfalls && GetWaterfallHit(ListChunk, Ray, Reach, out ChunkSurfaceHit Waterfall))
            {
                Hit = Waterfall;
                Found = true;
            }
            return Found;
        }

        private static bool GetWaterfallHit(IList<MapInfo> ListChunk, Ray Ray, float Reach, out ChunkSurfaceHit Hit)
        {
            Hit = new ChunkSurfaceHit();
            bool Found = false;
            foreach (MapInfo Chunk in ListChunk)
            {
                Ray Local = new Ray(Ray.Position - ChunkOrigin.Shift(Chunk), Ray.Direction);
                foreach (WaterVolume Water in Chunk.Water)
                {
                    if (Water.GetWaterfallHit(Local, Reach, out float Distance, out Vector3 Normal))
                    {
                        Reach = Distance;
                        Hit = new ChunkSurfaceHit(Chunk, Ray.Position + Ray.Direction * Distance, Normal, Distance);
                        Found = true;
                    }
                }
            }
            return Found;
        }

        internal static bool HasTemporaryWall(MapInfo Area, Vector3 Position, Vector3 Inward, float Reach)
        {
            Vector3 Origin = ChunkOrigin.ModelWorld(Position, ChunkOrigin.Shift(Area)) + Vector3.Up * .1f;
            Ray Ray = new Ray(Origin, new Vector3(Inward.X, 0f, Inward.Y));
            MapInfo[] ArrayChunk = new MapInfo[] { Area };
            if (ChunkSolidQuery.TryRay(ArrayChunk, Ray, Reach, int.MaxValue, out ChunkSurfaceHit Solid) && Solid.Building != null
                && Solid.Building.Kind == BuildingKind.FlimsyWall && Vector3.Dot(Solid.Normal, -Ray.Direction) > .94f)
            {
                return true;
            }
            return GetWaterfallHit(ArrayChunk, Ray, Reach, out ChunkSurfaceHit Hit) && Vector3.Dot(Hit.Normal, -Ray.Direction) > .94f;
        }

        // The height of the ground at the end of a straight way, followed from its start half a foot at a time: a slope is climbed or descended, and neither a roof above
        // the way nor the ground under a ledge is taken for it. Where no ground is within a step, the height stays as it was. Both points are in the frame of the
        // creature's chunk.
        public static float GetHeightAlong(PlayerCharacter Creature, Vector3 Start, Vector3 Destination)
        {
            MapInfo Area = CombatFrame.FrameOf(Creature);
            float Height = Start.Z;
            if (Area == null)
            {
                return Height;
            }

            Vector3 Shift = ChunkOrigin.Shift(Area);
            float StepHeight = PhysicsManager.CharacterStepHeight;
            float Length = new Vector2(Destination.X - Start.X, Destination.Y - Start.Y).Length();
            int Segments = Convert.ToInt32(MathF.Ceiling(Length / PracticeMath.ToUnits(.5f)));
            for (int S = 1; S <= Segments; S++)
            {
                Vector3 Point = Vector3.Lerp(Start, Destination, S / (float)Segments);
                Point.Z = Height;
                Ray Probe = new Ray(ChunkOrigin.ModelWorld(Point, Shift) + Vector3.Up * StepHeight, Vector3.Down);
                if (Pick(CombatFrame.ChunksToward(Creature, Point), Probe, StepHeight * 2f, false, out ChunkSurfaceHit Ground) && Ground.Normal.Y > .6f)
                {
                    Height = Ground.WorldPosition.Y - Shift.Y;
                }
            }

            return Height;
        }

        internal static bool GetGround(PlayerCharacter Character, MapInfo[] ArrayChunk, Vector3 Point, out Vector3 Ground, out bool Temporary, out BuildingItem FlimsyFloor)
        {
            MapInfo Area = ArrayChunk[0];
            float StepHeight = PhysicsManager.CharacterStepHeight;
            bool Found = Character.Movement.Physics.GetJumpGround(Character, Point, out Ground);
            if (!Found && Character.Movement.Physics.GetFootGround(Character, Point.X, Point.Y, out GroundContact Contact) && Math.Abs(Contact.Height - Point.Z) <= StepHeight)
            {
                Ground.Z = Contact.Height;
                Found = true;
            }
            Temporary = false;
            FlimsyFloor = null;
            Ray Ray = new Ray(ChunkOrigin.ModelWorld(Point, ChunkOrigin.Shift(Area)) + Vector3.Up * StepHeight, Vector3.Down);
            if (ChunkSolidQuery.TryRay(ArrayChunk, Ray, StepHeight * 2f, int.MaxValue, out ChunkSurfaceHit Hit) && Hit.Normal.Y > .6f)
            {
                float Height = Hit.LocalPosition.Y;
                if (!Found || Height > Ground.Z)
                {
                    Ground.Z = Height;
                    Found = true;
                    if (Hit.Building != null && Hit.Building.Kind == BuildingKind.FlimsyFloor)
                    {
                        FlimsyFloor = Hit.Building;
                        Temporary = true;
                    }
                }
            }

            Vector3 WaterPoint = Point;
            WaterPoint.Z -= StepHeight;
            WaterSample Water = WaterPlace.Sample(Area.Water, WaterPoint, StepHeight * 2f, Area.Heights);
            float WaterHeight = Point.Z - StepHeight * 2f;
            if (Water.Hit)
            {
                WaterHeight = Water.Surface;
            }
            if (Ocean.Covers(Area.Heights, Point.X, Point.Y))
            {
                WaterHeight = Math.Max(WaterHeight, Ocean.Level);
            }
            if (Math.Abs(WaterHeight - Point.Z) <= StepHeight && (!Found || WaterHeight > Ground.Z))
            {
                Ground.Z = WaterHeight;
                Temporary = true;
                FlimsyFloor = null;
                Found = true;
            }
            return Found;
        }
    }
}
