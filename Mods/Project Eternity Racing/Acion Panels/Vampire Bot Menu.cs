using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Drives a vampire bot once its vampire race lets the vampires start. Until then the ship gets no input and stays on the grid.
    /// </summary>
    public class ActionPanelVampireBot : ActionPanelRacing
    {
        private readonly RacingBot Bot;
        private readonly VampireRace ActiveVampireRace;

        public ActionPanelVampireBot(Vehicule ActiveVehicule, RacingBot Bot, VampireRace ActiveVampireRace)
            : base("Vampire Bot", ActiveVehicule, false)
        {
            this.Bot = Bot;
            this.ActiveVampireRace = ActiveVampireRace;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveVampireRace.HasVampireStarted)
            {
                Bot.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelVampireBot(ActiveVehicule, Bot, ActiveVampireRace);
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }
    }
}
