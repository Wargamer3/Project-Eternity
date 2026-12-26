using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The clip of a dodge, from the side the body jumps to as it faces its foe.
    public static class ActionDodge
    {
        // The clips are made to last this long.
        public const double ClipSeconds = .6d;

        public static List<string> GetClipNames(string HandsName)
        {
            return new List<string> { "Dodge Forward " + HandsName, "Dodge Back " + HandsName, "Dodge Left " + HandsName, "Dodge Right " + HandsName };
        }

        public static string GetClipName(Vector3 Direction, float FacingYaw, string HandsName)
        {
            float Side = MathHelper.WrapAngle(MathF.Atan2(Direction.X, Direction.Y) - FacingYaw);
            if (Math.Abs(Side) <= MathHelper.PiOver4)
            {
                return "Dodge Forward " + HandsName;
            }

            if (Math.Abs(Side) >= MathHelper.PiOver4 * 3f)
            {
                return "Dodge Back " + HandsName;
            }

            if (Side > 0f)
            {
                return "Dodge Left " + HandsName;
            }

            return "Dodge Right " + HandsName;
        }
    }
}
