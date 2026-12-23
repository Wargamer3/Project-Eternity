using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Drives a time attack's ghost, which gives its ship no input: the ghost run holds the ship on the poses of the best race.
    /// </summary>
    public class ActionPanelRacingGhost : ActionPanelRacing
    {
        public ActionPanelRacingGhost(Vehicule ActiveVehicule)
            : base("Racing Ghost", ActiveVehicule, false)
        {
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelRacingGhost(ActiveVehicule);
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }
    }
}
