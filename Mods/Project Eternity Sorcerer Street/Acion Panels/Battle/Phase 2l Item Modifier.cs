using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelBattleItemModifierPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleItemModifierPhase";
        public const string RequirementName = "Sorcerer Street Item Phase";

        private readonly bool IsInvaderTurn;
        private bool CreatureStatsAdded;

        public ActionPanelBattleItemModifierPhase(SorcererStreetMap Map, BattleContent BattleAssets, bool IsInvaderTurn)
            : base(Map, PanelName, BattleAssets)
        {
            this.IsInvaderTurn = IsInvaderTurn;
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            Battle.SetBattleAbilityOwnerForTurn(IsInvaderTurn);
            Battle.AbilitySequence.StartAbilities(RequirementName);

            BattleCreatureInfo ItemHolder = GetItemHolder(Battle);
            if (Battle.Items.GivesCreatureStats(ItemHolder))
            {
                BattleItemActivationAnimation.QueueItemActivation(Battle, ItemHolder, ItemHolder.Item);
            }
        }

        private BattleCreatureInfo GetItemHolder(SorcererStreetBattleContext Battle)
        {
            if (IsInvaderTurn)
            {
                return Battle.InvaderCreature;
            }

            return Battle.DefenderCreature;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle) || Battle.DrawMessage.HoldsBattleEntry)
            {
                return;
            }

            if (Battle.AbilitySequence.Update(gameTime, Map.Content))
            {
                return;
            }

            BattleCreatureInfo ItemHolder = GetItemHolder(Battle);
            if (!CreatureStatsAdded && Battle.Items.GivesCreatureStats(ItemHolder))
            {
                CreatureStatsAdded = true;
                Battle.Items.AddCreatureStats(ItemHolder);
                Battle.AbilityPlayback.PlayStatGainSound();
                return;
            }

            RemoveFromPanelList(this);
            if (Battle.HasDisplacedCreature())
            {
                AddToPanelListAndSelect(new ActionPanelBattleAttackPhase(Map, BattleAssets));
                return;
            }

            if (IsInvaderTurn)
            {
                AddToPanelListAndSelect(new ActionPanelBattleLandBonusPhase(Map, BattleAssets));
            }
            else if (Battle.HasCreatureWithoutHP())
            {
                AddToPanelListAndSelect(new ActionPanelBattleAttackPhase(Map, BattleAssets));
            }
            else
            {
                AddToPanelListAndSelect(new ActionPanelBattleBoostPhase(Map, BattleAssets, true));
            }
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
            return new ActionPanelBattleItemModifierPhase(Map, BattleAssets, IsInvaderTurn);
        }
    }
}
