using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class ActionPanelAdminMenu : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "AdminMenu";

        protected ActionPanelAdminMenu(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, bool CanCancel)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, CanCancel)
        {
        }

        public static ActionPanel Open(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Holder)
        {
            if (Owner.Session.InDungeon)
            {
                return new ActionPanelDungeonEditor(Owner, MapManager, Holder);
            }

            return new ActionPanelWorldEditor(Owner, MapManager, Holder);
        }

        protected override void OnCancelPanel()
        {
            Owner.Session.CloseAdmin();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

    }
}
