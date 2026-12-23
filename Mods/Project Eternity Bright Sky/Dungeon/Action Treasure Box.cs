using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CTreasureBox: a treasure box of the floor, its place, what it does when it is used (Flags) and holds. A mimic's box keeps its monster's
    /// number and its param as the first item.
    /// </summary>
    public class ActionTreasureBox
    {
        public enum States { None, Unopened, Opened }

        /// <summary>
        /// The box's flags: locked or trapped, the trap (poison, explosion, weapon damage), then what it is (one item, the clown's two, a mimic or
        /// empty).
        /// </summary>
        public const int FlagPlain = 0x1;
        public const int FlagLocked = 0x2;
        public const int FlagTrapped = 0x4;
        public const int FlagPoison = 0x8;
        public const int FlagExplosion = 0x10;
        public const int FlagWeaponDamage = 0x20;
        public const int FlagOneItem = 0x40;
        public const int FlagTwoItems = 0x80;
        public const int FlagMimic = 0x100;
        public const int FlagEmpty = 0x200;
        public const int NoItem = -1;

        public States State;
        public Vector3 Position;
        public float Facing;
        public int Flags;
        public int FirstItem;
        public int FirstCount;
        public int SecondItem;
        public int SecondCount;

        /// <summary>
        /// _SET_TB_ANGLE: the lid's turn in 45 degrees (the bounce goes past 3).
        /// </summary>
        public float LidOpen;
        public List<CollisionTriangle> ListCollisionTriangle;

        public Matrix World
        {
            get
            {
                return Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Position);
            }
        }

        public ActionTreasureBox()
        {
            State = States.None;
            ListCollisionTriangle = new List<CollisionTriangle>();
        }
    }
}
