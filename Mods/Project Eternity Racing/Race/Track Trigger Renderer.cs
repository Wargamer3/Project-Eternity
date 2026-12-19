using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws the trigger boxes of the track's weapon depots, in orange, and of its repair bays, in green, as see-through boxes.
    /// </summary>
    public class TrackTriggerRenderer
    {
        private const float BoxOpacity = 0.3f;

        private readonly ShapeMesh BoxShape;
        private readonly TranslucentShapeDrawer BoxDrawer;
        private readonly Color WeaponDepotColor;
        private readonly Color RepairBayColor;

        public TrackTriggerRenderer(GraphicsDevice BoxGraphicsDevice)
        {
            BoxShape = ShapeMesh.CreateUnitBox();
            BoxDrawer = new TranslucentShapeDrawer(BoxGraphicsDevice);
            WeaponDepotColor = new Color(0.8f, 0.5f, 0.1f);
            RepairBayColor = new Color(0.1f, 0.6f, 0.2f);
        }

        public void Draw(List<WeaponDepot> ListWeaponDepot, List<RepairBay> ListRepairBay, Matrix View, Matrix Projection)
        {
            BoxDrawer.Begin(View, Projection);
            foreach (WeaponDepot DrawnWeaponDepot in ListWeaponDepot)
            {
                BoxDrawer.Draw(BoxShape, DrawnWeaponDepot.Box.WorldMatrix, WeaponDepotColor, BoxOpacity);
            }

            foreach (RepairBay DrawnRepairBay in ListRepairBay)
            {
                BoxDrawer.Draw(BoxShape, DrawnRepairBay.Box.WorldMatrix, RepairBayColor, BoxOpacity);
            }

            BoxDrawer.End();
        }
    }
}
