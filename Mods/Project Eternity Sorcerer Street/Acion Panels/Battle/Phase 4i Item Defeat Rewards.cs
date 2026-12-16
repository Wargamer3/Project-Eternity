using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>What the item of a defeated creature leaves behind, once the creature's own rewards were given. The victory abilities follow.</summary>
    public sealed class ActionPanelBattleItemDefeatRewardsPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleItemDefeatRewardsPhase";
        public const string RequirementName = "Sorcerer Street Item Defeat Rewards";

        private readonly int AttackOrderIndex;

        public ActionPanelBattleItemDefeatRewardsPhase(SorcererStreetMap Map, BattleContent BattleAssets, int AttackOrderIndex)
            : base(Map, PanelName, BattleAssets)
        {
            this.AttackOrderIndex = AttackOrderIndex;
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            Battle.StartDefeatedCreatureAbilities(Battle.GetCreatureInAttackOrder(AttackOrderIndex), RequirementName);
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
            AddToPanelListAndSelect(new ActionPanelBattleVictoryPhase(Map, BattleAssets, AttackOrderIndex));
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
            return new ActionPanelBattleItemDefeatRewardsPhase(Map, BattleAssets, AttackOrderIndex);
        }
    }
}
