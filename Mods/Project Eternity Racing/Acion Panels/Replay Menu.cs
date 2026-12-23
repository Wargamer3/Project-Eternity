using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Drives a ship of a replay, which the replay holds on its recorded poses: the panel only gives its thrusters the thrust the ship had.
    /// </summary>
    public class ActionPanelRacingReplay : ActionPanelRacing
    {
        private readonly RaceReplayRun ReplayRun;
        private readonly int ShipIndex;

        public ActionPanelRacingReplay(Vehicule ActiveVehicule, RaceReplayRun ReplayRun, int ShipIndex)
            : base("Racing Replay", ActiveVehicule, false)
        {
            this.ReplayRun = ReplayRun;
            this.ShipIndex = ShipIndex;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            ReplayRun.GetShipState(ShipIndex).ApplyInput(ActiveVehicule);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelRacingReplay(ActiveVehicule, ReplayRun, ShipIndex);
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }
    }
}
