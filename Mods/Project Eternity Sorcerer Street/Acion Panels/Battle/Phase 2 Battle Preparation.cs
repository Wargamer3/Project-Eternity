using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelBattlePreparationPhase : ActionPanelBattle
    {
        private const string PanelName = "BattlePreparationPhase";
        private readonly BattlePreparationSequence Preparation;

        public ActionPanelBattlePreparationPhase(SorcererStreetMap Map, BattleContent BattleAssets)
            : base(Map, PanelName, BattleAssets)
        {
            Preparation = new BattlePreparationSequence(Map.GlobalSorcererStreetBattleContext);
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            bool FirstCommit = !Battle.BattleItemsCommitted;
            Preparation.StartPreparation(false);
            if (FirstCommit && !Map.IsServer && Map.Content != null)
            {
                Battle.AbilityPlayback.DrawMessage.ShowSuppression(Battle.BattleSuppression, Battle.CanUseEndBattleEffects);
            }

            Map.UpdateTotalMagic();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle) || Battle.AbilityPlayback.DrawMessage.HoldsBattleEntry)
            {
                return;
            }

            if (Battle.AbilityPlayback.Update(gameTime, Map.Content))
            {
                return;
            }

            Preparation.AdvancePreparation();
            if (Preparation.IsComplete)
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelBattleAttackPhase(Map, BattleAssets));
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ReadPlayerInfo(BR, Map);
            Map.GlobalSorcererStreetBattleContext.RestoreBattleItemQuotes(BR.ReadInt32(), BR.ReadInt32());
            OnSelect();
        }

        public override void DoWrite(ByteWriter BW)
        {
            WritePlayerInfo(BW, Map);
            BW.AppendInt32(Map.GlobalSorcererStreetBattleContext.InvaderItemPayment.Cost);
            BW.AppendInt32(Map.GlobalSorcererStreetBattleContext.DefenderItemPayment.Cost);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattlePreparationPhase(Map, BattleAssets);
        }
    }
}
