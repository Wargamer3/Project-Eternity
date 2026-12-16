using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The end-of-battle abilities of a creature that is still alive once the recovery is over. They play for the creature that attacked first, then for the other. The rewards follow.</summary>
    public sealed class ActionPanelBattleAfterRecoveryPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAfterRecoveryPhase";
        public const string RequirementName = "Sorcerer Street After Battle Recovery";

        private readonly int AttackOrderIndex;

        public ActionPanelBattleAfterRecoveryPhase(SorcererStreetMap Map, BattleContent BattleAssets, int AttackOrderIndex)
            : base(Map, PanelName, BattleAssets)
        {
            this.AttackOrderIndex = AttackOrderIndex;
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            Battle.StartCreatureAbilities(Battle.GetCreatureInAttackOrder(AttackOrderIndex), RequirementName);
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
                AddToPanelListAndSelect(new ActionPanelBattleAfterRecoveryPhase(Map, BattleAssets, 1));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleDefeatRewardsPhase(Map, BattleAssets, 0));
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
            return new ActionPanelBattleAfterRecoveryPhase(Map, BattleAssets, AttackOrderIndex);
        }
    }
}
