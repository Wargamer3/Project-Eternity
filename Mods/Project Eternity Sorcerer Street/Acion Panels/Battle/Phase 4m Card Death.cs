using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Plays the death of the cards that were defeated, then the discard of their items. The transformed creatures get their original card back next.</summary>
    public sealed class ActionPanelBattleCardDeathPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleCardDeathPhase";

        public ActionPanelBattleCardDeathPhase(SorcererStreetMap Map, BattleContent BattleAssets)
            : base(Map, PanelName, BattleAssets)
        {
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            BattleCardDeathAnimation.QueueCardDeathAnimation(Battle, Battle.InvaderCreature);
            BattleCardDeathAnimation.QueueCardDeathAnimation(Battle, Battle.DefenderCreature);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (Battle.AbilityPlayback.UpdateQueuedAnimation(gameTime, Map.Content))
            {
                return;
            }

            if (BattleItemDiscardAnimation.HasDefeatedItem(Battle.InvaderCreature) || BattleItemDiscardAnimation.HasDefeatedItem(Battle.DefenderCreature))
            {
                BattleItemDiscardAnimation.QueueDefeatedItemDiscard(Battle, Battle.InvaderCreature);
                BattleItemDiscardAnimation.QueueDefeatedItemDiscard(Battle, Battle.DefenderCreature);
                return;
            }

            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelBattleTransformationRestorePhase(Map, BattleAssets, true));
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
            return new ActionPanelBattleCardDeathPhase(Map, BattleAssets);
        }
    }
}
