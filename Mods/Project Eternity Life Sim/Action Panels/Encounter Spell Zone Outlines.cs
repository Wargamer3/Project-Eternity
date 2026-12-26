using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shows on the ground the zones that spells leave on the field during an encounter, each frame.
    public static class EncounterSpellZoneOutlines
    {
        private const int RingPointCount = 48;
        private const float LookOpacity = .6f;

        private static readonly Color ZoneColor = new Color(170, 110, 255, 170);
        private static readonly Color MovedZoneColor = new Color(120, 255, 160, 200);
        private static readonly Color DifficultZoneColor = new Color(255, 170, 60, 190);

        // ListViewer: the combatants of the players who see the field. A hidden zone shows once one of them knows it.
        public static void Add(Skirmish Fight, List<PlayerCharacter> ListViewer, NavMapGameManager MapManager)
        {
            foreach (SpellZone ActiveZone in Fight.GetSpellZones())
            {
                // A zone along a barrier is drawn with the barrier.
                if (ActiveZone.AlongBarrier != SpellZone.BarrierParts.None || !IsSeen(Fight, ActiveZone, ListViewer))
                {
                    continue;
                }

                MapInfo Frame = ActiveZone.SourceSpell.SpellUser.SharedMapContex.CurrentMapInfo;
                Color OutlineColor = ZoneColor;
                if (ActiveZone.SourceSpell.Look != null)
                {
                    OutlineColor = new Color(new Vector4(ActiveZone.SourceSpell.Look.LightColor, LookOpacity));
                }
                else if (ActiveZone.SlowsMovement())
                {
                    OutlineColor = DifficultZoneColor;
                }

                if (ActiveZone.Trail != null)
                {
                    AddTrail(ActiveZone.Trail, MapManager, OutlineColor);
                }
                else if (ActiveZone.Squares != null)
                {
                    foreach (Point Square in ActiveZone.Squares.GetSquares(ActiveZone.GetPlacedArea()))
                    {
                        AddSquare(new SpellZoneSquareTarget(ActiveZone, Square), MapManager, OutlineColor);
                    }
                }
                else
                {
                    AddArea(ActiveZone.GetArea(Frame), Frame, MapManager, OutlineColor);
                }
            }
        }

        // True unless it is hidden from the viewers.
        public static bool IsSeen(Skirmish Fight, SpellZone ShownZone, List<PlayerCharacter> ListViewer)
        {
            return ShownZone.Secrecy == null || IsKnown(Fight, ShownZone, ListViewer);
        }

        private static bool IsKnown(Skirmish Fight, SpellZone HiddenZone, List<PlayerCharacter> ListViewer)
        {
            foreach (PlayerCharacter Viewer in ListViewer)
            {
                if (HiddenZone.Secrecy.IsKnownTo(Fight, HiddenZone.SourceSpell.SpellUser, Viewer))
                {
                    return true;
                }
            }

            return false;
        }

        public static void AddSquare(SpellZoneSquareTarget Target, NavMapGameManager MapManager, Color OutlineColor)
        {
            AddLoop(Target.Zone.Squares.GetCorners(Target.Square), Target.Zone.GetPlacedArea().Frame, MapManager, OutlineColor);
        }

        private static void AddTrail(SpellZoneTrail Trail, NavMapGameManager MapManager, Color OutlineColor)
        {
            foreach (SpellTrailStretch LaidStretch in Trail.ListStretch)
            {
                Vector3 Shift = ChunkOrigin.Shift(LaidStretch.Frame);
                List<Vector3> ListPoint = new List<Vector3>();
                foreach (Vector3 LeftPoint in Trail.GetLeftPoints(LaidStretch))
                {
                    ListPoint.Add(ChunkOrigin.ModelWorld(LeftPoint, Shift));
                }

                if (ListPoint.Count > 1)
                {
                    MapManager.AddGroundPath(ListPoint, PracticeMath.ToUnits(SpellZoneTrail.WidthFeet), OutlineColor);
                }
            }
        }

        // Shows where the zone of the spell would be with its center at the point, as its user chooses where it moves. The point is in the frame of the spell user's
        // chunk.
        public static void AddMoved(ActiveSpell MovedSpell, Vector3 Point, NavMapGameManager MapManager)
        {
            MapInfo Frame = CombatFrame.FrameOf(MovedSpell.SpellUser);
            AddArea(MovedSpell.ListZone[0].GetArea(Frame).CreateMoved(Point - MovingZoneRules.GetCenter(MovedSpell)), Frame, MapManager, MovedZoneColor);
        }

        // Shows where the area of a spell would be, as its user chooses the point it is aimed at.
        public static void AddAimed(SpellDamageArea AimedArea, NavMapGameManager MapManager)
        {
            AddArea(AimedArea, AimedArea.Frame, MapManager, MovedZoneColor);
        }

        // Shows the way a creature would move, as its mover points the direction. The point is in the frame of the chooser's chunk.
        public static void AddMovement(SpaceChoice Choice, Vector3 Point, NavMapGameManager MapManager)
        {
            Vector3 Shift = ChunkOrigin.Shift(CombatFrame.FrameOf(Choice.Chooser));
            List<Vector3> ListPoint = new List<Vector3>();
            ListPoint.Add(ChunkOrigin.ModelWorld(Choice.Origin, Shift));
            ListPoint.Add(ChunkOrigin.ModelWorld(Choice.GetDestination(Point), Shift));
            MapManager.AddGroundPath(ListPoint, 6f, MovedZoneColor);
        }

        private static void AddArea(SpellDamageArea ZoneArea, MapInfo Frame, NavMapGameManager MapManager, Color OutlineColor)
        {
            foreach (SpellDamageArea AreaPiece in ZoneArea.GetPieces())
            {
                AddPiece(AreaPiece, Frame, MapManager, OutlineColor);
            }
        }

        private static void AddPiece(SpellDamageArea ZoneArea, MapInfo Frame, NavMapGameManager MapManager, Color OutlineColor)
        {
            Vector3 Shift = ChunkOrigin.Shift(Frame);
            if (ZoneArea.Shape == SpellDamageArea.Shapes.Sphere)
            {
                MapManager.AddGroundRing(ChunkOrigin.ModelWorld(ZoneArea.Origin, Shift), ZoneArea.Size, 3f, OutlineColor);
                return;
            }

            AddLoop(GetCorners(ZoneArea), Frame, MapManager, OutlineColor);
        }

        // A closed line on the ground through the corners, in the frame of the map given.
        private static void AddLoop(List<Vector3> ListCorner, MapInfo Frame, NavMapGameManager MapManager, Color OutlineColor)
        {
            Vector3 Shift = ChunkOrigin.Shift(Frame);
            List<Vector3> ListPoint = new List<Vector3>();
            foreach (Vector3 Corner in ListCorner)
            {
                ListPoint.Add(ChunkOrigin.ModelWorld(Corner, Shift));
            }

            ListPoint.Add(ListPoint[0]);
            MapManager.AddGroundPath(ListPoint, 3f, OutlineColor);
        }

        // The outline of an area on the ground, in its own frame: the corners of a cube, a line or a cone, or points all around a sphere.
        public static List<Vector3> GetEdge(SpellDamageArea ZoneArea)
        {
            if (ZoneArea.Shape != SpellDamageArea.Shapes.Sphere)
            {
                return GetCorners(ZoneArea);
            }

            List<Vector3> ListPoint = new List<Vector3>();
            for (int P = 0; P < RingPointCount; P++)
            {
                float Angle = P * MathHelper.TwoPi / RingPointCount;
                ListPoint.Add(ZoneArea.Origin + new Vector3(System.MathF.Cos(Angle), System.MathF.Sin(Angle), 0f) * ZoneArea.Size);
            }

            return ListPoint;
        }

        // The corners of a cube, a line or a cone on the ground, in the frame of the area.
        private static List<Vector3> GetCorners(SpellDamageArea ZoneArea)
        {
            List<Vector3> ListCorner = new List<Vector3>();
            Vector3 Forward = ZoneArea.Direction;
            Vector3 Side = new Vector3(-Forward.Y, Forward.X, 0f);
            switch (ZoneArea.Shape)
            {
                case SpellDamageArea.Shapes.Cube:
                    ListCorner.Add(ZoneArea.Origin + new Vector3(-ZoneArea.Size, -ZoneArea.Size, 0f));
                    ListCorner.Add(ZoneArea.Origin + new Vector3(ZoneArea.Size, -ZoneArea.Size, 0f));
                    ListCorner.Add(ZoneArea.Origin + new Vector3(ZoneArea.Size, ZoneArea.Size, 0f));
                    ListCorner.Add(ZoneArea.Origin + new Vector3(-ZoneArea.Size, ZoneArea.Size, 0f));
                    break;

                case SpellDamageArea.Shapes.Line:
                    ListCorner.Add(ZoneArea.Origin - Side * ZoneArea.HalfWidth);
                    ListCorner.Add(ZoneArea.Origin + Forward * ZoneArea.Size - Side * ZoneArea.HalfWidth);
                    ListCorner.Add(ZoneArea.Origin + Forward * ZoneArea.Size + Side * ZoneArea.HalfWidth);
                    ListCorner.Add(ZoneArea.Origin + Side * ZoneArea.HalfWidth);
                    break;

                default:
                    // A cone covers a quarter of the circle around its origin.
                    ListCorner.Add(ZoneArea.Origin);
                    for (int A = -4; A <= 4; A++)
                    {
                        float Angle = MathHelper.PiOver4 * A / 4f;
                        Vector3 Ray = Forward * System.MathF.Cos(Angle) + Side * System.MathF.Sin(Angle);
                        ListCorner.Add(ZoneArea.Origin + Ray * ZoneArea.Size);
                    }
                    break;
            }

            return ListCorner;
        }
    }
}
