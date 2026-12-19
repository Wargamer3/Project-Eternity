using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    public class ActionPanelRacingBot : ActionPanelRacing
    {
        private readonly RacingBot Bot;

        public ActionPanelRacingBot(Vehicule ActiveVehicule, RaceStandings Standings, RaceProgress OwnProgress, RaceWeapons Weapons, RaceResets Resets, ShipWorld World,
            AIShipConstants AIShip, float DriverSkill, float AimingSkill, float Combativeness, int DesiredRank, BotDifficultyConstants BotDifficulty, bool IsHunter)
            : base("Racing Bot", ActiveVehicule, false)
        {
            Bot = new RacingBot(ActiveVehicule, Standings, OwnProgress, Weapons, Resets, World, AIShip, DriverSkill, AimingSkill, Combativeness, DesiredRank, BotDifficulty, IsHunter);
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            Bot.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        protected override ActionPanel Copy()
        {
            throw new NotImplementedException();
        }

        public override void DoWrite(ByteWriter BW)
        {
            throw new NotImplementedException();
        }

        public override void DoRead(ByteReader BR)
        {
            throw new NotImplementedException();
        }
    }
}
