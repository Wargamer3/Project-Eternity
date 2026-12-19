using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class RangedCoverRule
    {
        public static RangedCoverRule Active;

        public abstract int GetObjectArmorBonus(int OpenEdges);
        public abstract int GetCreatureArmorBonus(int SizeDifference);
    }

    internal readonly struct RangedCover
    {
        internal readonly bool Blocked;
        internal readonly int ArmorBonus;

        internal RangedCover(bool Blocked, int ArmorBonus)
        {
            this.Blocked = Blocked;
            this.ArmorBonus = ArmorBonus;
        }

        // True when nothing solid stands between the eyes of the viewer and the point, such as a space a spell user sees and teleports to. Like a measure of cover,
        // a field without ground or without a cover rule blocks nothing.
        // The point is in the frame of the viewer's chunk. A point in a neighboring chunk is checked against that chunk's solids too.
        internal static bool HasClearSight(PlayerCharacter Viewer, Vector3 Point)
        {
            MapInfo Area = Viewer.SharedMapContex.CurrentMapInfo;
            if (Area == null || RangedCoverRule.Active == null)
            {
                return true;
            }

            Vector3 Shift = ChunkOrigin.Shift(Area);
            float CenterHeight = PhysicsManager.CharacterLength * .5f;
            Vector3 Origin = ChunkOrigin.ModelWorld(Viewer.Position, Shift) + Vector3.Up * CenterHeight;
            Vector3 Center = ChunkOrigin.ModelWorld(Point, Shift) + Vector3.Up * CenterHeight;
            return !IsObstructed(GetChunksAlong(Area, ChunkCross.At(Center.X, Center.Z)), Origin, Center);
        }

        internal static RangedCover Measure(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            return Measure(Attacker, Target, Attacker.Position, CombatFrame.FrameOf(Attacker), Attacker);
        }

        // The origin is a point in the frame of the chunk given, as where a thrown weapon struck before. The attacker and the target may stand in different chunks:
        // the line between them is checked against the solids and the creatures of both.
        internal static RangedCover Measure(PlayerCharacter Attacker, PlayerCharacter Target, Vector3 OriginPosition, MapInfo OriginFrame, PlayerCharacter OriginCreature)
        {
            MapInfo TargetFrame = CombatFrame.FrameOf(Target);
            RangedCoverRule Rule = RangedCoverRule.Active;
            if (OriginFrame == null || TargetFrame == null || Rule == null)
            {
                return new RangedCover();
            }

            float CenterHeight = PhysicsManager.CharacterLength * .5f;
            Vector3 Origin = ChunkOrigin.ModelWorld(OriginPosition, ChunkOrigin.Shift(OriginFrame)) + Vector3.Up * CenterHeight;
            Vector3 Center = ChunkOrigin.ModelWorld(Target.Position, ChunkOrigin.Shift(TargetFrame)) + Vector3.Up * CenterHeight;
            MapInfo[] ArrayChunk = GetChunksAlong(OriginFrame, TargetFrame);
            if (!IsObstructed(ArrayChunk, Origin, Center))
            {
                return new RangedCover(false, GetCreatureCover(ArrayChunk, OriginCreature, Target, Origin, Center, Rule));
            }

            Vector3 Side = Vector3.Cross(Vector3.Up, Center - Origin);
            if (Side.LengthSquared() < .001f)
            {
                Side = Vector3.UnitX;
            }
            Side = Vector3.Normalize(Side) * (PhysicsManager.CharacterRadius * .85f);
            Vector3 Height = Vector3.Up * (CenterHeight * .8f);
            Vector3[] ArrayEdge = new Vector3[] { Center + Side, Center - Side, Center + Height, Center - Height };
            int OpenEdges = 0;
            foreach (Vector3 TargetEdge in ArrayEdge)
            {
                if (!IsObstructed(ArrayChunk, Origin, TargetEdge))
                {
                    OpenEdges++;
                }
            }
            if (OpenEdges == 0)
            {
                return new RangedCover(true, 0);
            }
            return new RangedCover(false, Rule.GetObjectArmorBonus(OpenEdges));
        }

        // The chunks a line between two chunks crosses: both of them, or the one when they are the same.
        private static MapInfo[] GetChunksAlong(MapInfo From, MapInfo To)
        {
            if (To == null || To == From)
            {
                return new MapInfo[] { From };
            }

            return new MapInfo[] { From, To };
        }

        private static bool IsObstructed(MapInfo[] ArrayChunk, Vector3 From, Vector3 To)
        {
            Vector3 Direction = To - From;
            float Length = Direction.Length();
            if (Length <= .1f)
            {
                return false;
            }
            Ray Path = new Ray(From, Direction / Length);
            float Reach = Length - .1f;
            return ChunkSolidQuery.TryRay(ArrayChunk, Path, Reach, int.MaxValue, out _) || ChunkSurfaceQuery.TryRay(ArrayChunk, Path, Reach, out _);
        }

        // The cover the creatures standing between the origin and the target give, in each of the chunks the line crosses. The points are in the world model space.
        private static int GetCreatureCover(MapInfo[] ArrayChunk, PlayerCharacter OriginCreature, PlayerCharacter Target, Vector3 Origin, Vector3 Center, RangedCoverRule Rule)
        {
            Vector3 Direction = Center - Origin;
            float Length = Direction.Length();
            if (Length <= .1f)
            {
                return 0;
            }
            Ray Path = new Ray(Origin, Direction / Length);
            Vector3 LowerCorner = new Vector3(-PhysicsManager.CharacterRadius, 0f, -PhysicsManager.CharacterRadius);
            Vector3 UpperCorner = new Vector3(PhysicsManager.CharacterRadius, PhysicsManager.CharacterLength, PhysicsManager.CharacterRadius);
            int LargestEndpoint = Math.Max(Convert.ToInt32(OriginCreature.CreatureSize.GetSize()), Convert.ToInt32(Target.CreatureSize.GetSize()));
            int Bonus = 0;
            foreach (MapInfo Chunk in ArrayChunk)
            {
                Vector3 Shift = ChunkOrigin.Shift(Chunk);
                foreach (PlayerCharacter InterveningCreature in Chunk.People)
                {
                    if (InterveningCreature == OriginCreature || InterveningCreature == Target || InterveningCreature.Combat.Dead || InterveningCreature.Combat.Prone)
                    {
                        continue;
                    }
                    Vector3 Feet = ChunkOrigin.ModelWorld(InterveningCreature.Position, Shift);
                    float? Entry = Path.Intersects(new BoundingBox(Feet + LowerCorner, Feet + UpperCorner));
                    if (Entry.HasValue && Entry.Value > .1f && Entry.Value < Length - .1f)
                    {
                        int SizeDifference = Convert.ToInt32(InterveningCreature.CreatureSize.GetSize()) - LargestEndpoint;
                        Bonus = Math.Max(Bonus, Rule.GetCreatureArmorBonus(SizeDifference));
                    }
                }
            }
            return Bonus;
        }
    }
}
