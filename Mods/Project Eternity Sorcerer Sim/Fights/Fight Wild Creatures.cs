using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Opens a fight against wild creatures and stays under the panels of that fight until they are gone.
    /// </summary>
    public sealed class ActionPanelFightWildCreatures : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "FightWildCreatures";

        private readonly WildFight OpenedFight;

        public ActionPanelFightWildCreatures(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, WildFight OpenedFight)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            this.OpenedFight = OpenedFight;
        }

        public override void OnSelect()
        {
            if (!OpenedFight.HasStarted())
            {
                OpenedFight.Start();
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (OpenedFight.IsOver())
            {
                RemoveFromPanelList(this);
                OpenedFight.Finish(Owner);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelFightWildCreatures(Owner, MapManager, ListActionMenuChoice, OpenedFight);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
