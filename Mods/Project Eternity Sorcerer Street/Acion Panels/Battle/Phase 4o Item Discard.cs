using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Discards the items still held after the card deaths, the invader's first, then shows the result.</summary>
    public sealed class ActionPanelBattleItemDiscardPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleItemDiscardPhase";

        public ActionPanelBattleItemDiscardPhase(SorcererStreetMap Map, BattleContent BattleAssets)
            : base(Map, PanelName, BattleAssets)
        {
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            BattleItemDiscardAnimation.QueueItemDiscard(Battle, Battle.InvaderCreature);
            BattleItemDiscardAnimation.QueueItemDiscard(Battle, Battle.DefenderCreature);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (Battle.AbilityPlayback.UpdateQueuedAnimation(gameTime, Map.Content))
            {
                return;
            }

            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelBattleResultPhase(Map, BattleAssets));
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ReadPlayerInfo(BR, Map);
        }

        public override void DoWrite(ByteWriter BW)
        {
            WritePlayerInfo(BW, Map);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleItemDiscardPhase(Map, BattleAssets);
        }
    }
}
