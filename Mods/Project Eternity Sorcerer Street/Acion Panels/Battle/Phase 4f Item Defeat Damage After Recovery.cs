using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The damage a defeated creature deals back, played again once the recovery is over. The creature that attacked first goes first. The abilities after the recovery follow.</summary>
    public sealed class ActionPanelBattleItemDefeatDamageAfterRecoveryPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleItemDefeatDamageAfterRecoveryPhase";

        private readonly int AttackOrderIndex;

        public ActionPanelBattleItemDefeatDamageAfterRecoveryPhase(SorcererStreetMap Map, BattleContent BattleAssets, int AttackOrderIndex)
            : base(Map, PanelName, BattleAssets)
        {
            this.AttackOrderIndex = AttackOrderIndex;
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            Battle.StartDefeatedCreatureAbilities(Battle.GetCreatureInAttackOrder(AttackOrderIndex), ActionPanelBattleItemDefeatDamagePhase.RequirementName);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle))
            {
                return;
            }

            if (Battle.AbilitySequence.Update(gameTime, Map.Content))
            {
                return;
            }

            RemoveFromPanelList(this);
            if (AttackOrderIndex == 0)
            {
                AddToPanelListAndSelect(new ActionPanelBattleItemDefeatDamageAfterRecoveryPhase(Map, BattleAssets, 1));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleAfterRecoveryPhase(Map, BattleAssets, 0));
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
            return new ActionPanelBattleItemDefeatDamageAfterRecoveryPhase(Map, BattleAssets, AttackOrderIndex);
        }
    }
}
