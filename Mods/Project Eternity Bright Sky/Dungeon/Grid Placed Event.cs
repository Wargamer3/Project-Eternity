using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An event box placed on a floor cell: its event number, its box in the world and the cell and template it belongs to, so the event can
    /// move the template's pieces (_EOH_SYNC_OBJ on the part's pieces).
    /// </summary>
    public class GridPlacedEvent
    {
        public readonly int EventNumber;
        public readonly Matrix World;
        public readonly string TemplateName;
        public readonly int Column;
        public readonly int Row;

        public GridPlacedEvent(int EventNumber, Matrix World, string TemplateName, int Column, int Row)
        {
            this.EventNumber = EventNumber;
            this.World = World;
            this.TemplateName = TemplateName;
            this.Column = Column;
            this.Row = Row;
        }

        /// <summary>
        /// CheckFuncEvent: the place is inside the box once it is brought back to the unit sphere.
        /// </summary>
        public bool Contains(Vector3 Place)
        {
            Vector3 Local = Vector3.Transform(Place, Matrix.Invert(World));
            return Local.Length() <= 1f;
        }
    }
}
