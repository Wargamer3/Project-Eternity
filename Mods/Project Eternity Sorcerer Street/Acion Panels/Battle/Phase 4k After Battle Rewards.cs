using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>What a creature and its item do once their rewards are given, such as an item going back to its owner's hand. The other creature's rewards follow, then the last abilities of a defeated creature.</summary>
    public sealed class ActionPanelBattleAfterBattleRewardsPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAfterBattleRewardsPhase";
        public const string RequirementName = "Sorcerer Street After Battle Rewards";

        private readonly int AttackOrderIndex;

        public ActionPanelBattleAfterBattleRewardsPhase(SorcererStreetMap Map, BattleContent BattleAssets, int AttackOrderIndex)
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
                AddToPanelListAndSelect(new ActionPanelBattleDefeatRewardsPhase(Map, BattleAssets, 1));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleLateDefeatPhase(Map, BattleAssets, 0));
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
            return new ActionPanelBattleAfterBattleRewardsPhase(Map, BattleAssets, AttackOrderIndex);
        }
    }
}
