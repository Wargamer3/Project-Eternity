using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Opens the preparation: the chosen items are paid for and revealed, then the protection abilities play.</summary>
    public sealed class ActionPanelBattlePreparationPhase : ActionPanelBattle
    {
        private const string PanelName = "BattlePreparationPhase";

        public ActionPanelBattlePreparationPhase(SorcererStreetMap Map, BattleContent BattleAssets)
            : base(Map, PanelName, BattleAssets)
        {
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            bool FirstCommit = !Battle.BattleItemsCommitted;
            Battle.Items.CommitBattleItems();

            if (FirstCommit && !Map.IsServer && Map.Content != null)
            {
                Battle.DrawMessage.ShowSuppression(Battle.BattleSuppression, Battle.CanUseEndBattleEffects);
            }

            Map.UpdateTotalMagic();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (Battle.DrawMessage.HoldsBattleEntry)
            {
                return;
            }

            RemoveFromPanelList(this);
            if (Battle.HasDisplacedCreature())
            {
                AddToPanelListAndSelect(new ActionPanelBattleAttackPhase(Map, BattleAssets));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleProtectionPhase(Map, BattleAssets, true));
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ReadPlayerInfo(BR, Map);
            Map.GlobalSorcererStreetBattleContext.Items.RestoreBattleItemQuotes(BR.ReadInt32(), BR.ReadInt32());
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
