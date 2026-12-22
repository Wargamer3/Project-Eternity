using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An event box placed on a floor cell: its event number, its box in the world and the cell and part it belongs to, so the event can move the
    /// part's pieces (_EOH_SYNC_OBJ).
    /// </summary>
    public class GridPlacedEvent
    {
        public readonly int EventNumber;
        public readonly GridMapEvent Definition;
        public readonly Matrix World;

        /// <summary>
        /// The part GridFloor.GetRoomPart gives, empty for a box of the map itself.
        /// </summary>
        public readonly string PartName;
        public readonly int Column;
        public readonly int Row;

        /// <summary>
        /// FUNC_NAME, and whether the box answers (_FUNC_POINT_SHOW).
        /// </summary>
        public readonly string Name;
        public bool IsShown;

        public GridPlacedEvent(GridMapEvent Definition, Matrix World, string PartName, int Column, int Row)
        {
            this.Definition = Definition;
            this.World = World;
            EventNumber = Definition.EventNumber;
            Name = Definition.Name;
            this.PartName = PartName;
            this.Column = Column;
            this.Row = Row;
            IsShown = true;
        }

        /// <summary>
        /// The box's turn round the vertical (EVENT_DATA_ROTATION).
        /// </summary>
        public float GetAngle()
        {
            return (float)Math.Atan2(World.M31, World.M33);
        }

        /// <summary>
        /// CheckFuncEvent: whether the box starts by that button (StoryEventPlayer.ButtonTouch, ButtonConfirm or ButtonItem).
        /// </summary>
        public bool IsStartedBy(int Button)
        {
            if (!Definition.IsConfirmStarted && !Definition.IsItemStarted)
            {
                return true;
            }

            return (Button == StoryEventPlayer.ButtonConfirm && Definition.IsConfirmStarted) || (Button == StoryEventPlayer.ButtonItem && Definition.IsItemStarted);
        }

        /// <summary>
        /// CheckFuncEvent: the place is inside the box once it is brought back to the unit sphere.
        /// </summary>
        public bool Contains(Vector3 Place)
        {
            if (!IsShown)
            {
                return false;
            }

            Vector3 Local = Vector3.Transform(Place, Matrix.Invert(World));
            return Local.Length() <= 1f;
        }
    }
}
