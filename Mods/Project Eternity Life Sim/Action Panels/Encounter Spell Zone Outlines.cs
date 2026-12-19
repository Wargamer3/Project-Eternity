using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shows on the ground the zones that spells leave on the field during an encounter, each frame.
    public static class EncounterSpellZoneOutlines
    {
        private static readonly Color ZoneColor = new Color(170, 110, 255, 170);
        private static readonly Color DifficultZoneColor = new Color(255, 170, 60, 190);

        public static void Add(Skirmish Fight, NavMapGameManager MapManager)
        {
            foreach (SpellZone ActiveZone in Fight.GetSpellZones())
            {
                MapInfo Frame = ActiveZone.SourceSpell.SpellUser.SharedMapContex.CurrentMapInfo;
                Vector3 Shift = ChunkOrigin.Shift(Frame);
                SpellDamageArea ZoneArea = ActiveZone.GetArea(Frame);
                Color OutlineColor = ZoneColor;
                if (ActiveZone.ExtraStrideCost > 0)
                {
                    OutlineColor = DifficultZoneColor;
                }

                if (ZoneArea.Shape == SpellDamageArea.Shapes.Sphere)
                {
                    MapManager.AddGroundRing(ChunkOrigin.ModelWorld(ZoneArea.Origin, Shift), ZoneArea.Size, 3f, OutlineColor);
                    continue;
                }

                List<Vector3> ListCorner = GetCorners(ZoneArea);
                List<Vector3> ListPoint = new List<Vector3>();
                foreach (Vector3 Corner in ListCorner)
                {
                    ListPoint.Add(ChunkOrigin.ModelWorld(Corner, Shift));
                }

                ListPoint.Add(ListPoint[0]);
                MapManager.AddGroundPath(ListPoint, 3f, OutlineColor);
            }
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
