using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A treasure box standing on a floor (TREASURE_BOX), or a mimic disguised as one (SetMimicEvent). A large box holds a weapon and may
    /// be trapped, a small box holds an item or an attachment. Toan opens it from its event, a circle of 8 in front of it.
    /// </summary>
    public class DungeonTreasureBox
    {
        public enum BoxKinds { Large, Small }

        /// <summary>
        /// Trap number 0 opens a large box at once; 1 to 4 run the dungeon script's program 15, 5 its program 16.
        /// </summary>
        public const int NoTrap = 0;
        public const float EventRadius = 8f;

        private const float LargeEventDistance = 10f;
        private const float SmallEventDistance = 8f;

        public readonly Vector3 Position;
        public readonly BoxKinds Kind;

        /// <summary>
        /// What the box holds, or null for a mimic.
        /// </summary>
        public readonly DungeonBoxItem Content;

        /// <summary>
        /// The box's trap; a key or a right guess disarms it (_RESET_ITEM_TRAP).
        /// </summary>
        public int TrapNumber;

        /// <summary>
        /// The mimic disguised as the box, or null for a real box.
        /// </summary>
        public readonly DungeonMonster Mimic;

        /// <summary>
        /// Where Toan stands to open the box: in front of it (toward +Z), nearer for a small box.
        /// </summary>
        public readonly Vector3 EventPosition;

        /// <summary>
        /// Shown on the floor; a revealed mimic's box goes away.
        /// </summary>
        public bool IsUsed;

        /// <summary>
        /// Whether Toan can still open the box from its event (events[].kind is not DNG_EVENT_NONE).
        /// </summary>
        public bool HasEvent;

        /// <summary>
        /// Until opened (the mini map only shows closed boxes).
        /// </summary>
        public bool IsClosed;

        /// <summary>
        /// Degrees the lid is turned about its hinge; it opens toward negative angles.
        /// </summary>
        public float LidAngle;

        /// <summary>
        /// The triangles of the box's collision mesh on the floor, taken away when the box stops being used.
        /// </summary>
        public readonly List<CollisionTriangle> ListCollisionTriangle;

        public DungeonTreasureBox(Vector3 Position, BoxKinds Kind, DungeonBoxItem Content, int TrapNumber, DungeonMonster Mimic)
        {
            this.Position = Position;
            this.Kind = Kind;
            this.Content = Content;
            this.TrapNumber = TrapNumber;
            this.Mimic = Mimic;

            float EventDistance = SmallEventDistance;
            if (Kind == BoxKinds.Large)
            {
                EventDistance = LargeEventDistance;
            }

            EventPosition = Position + new Vector3(0f, 0f, EventDistance);
            IsUsed = true;
            HasEvent = true;
            IsClosed = true;
            LidAngle = 0f;
            ListCollisionTriangle = new List<CollisionTriangle>();
        }
    }
}
