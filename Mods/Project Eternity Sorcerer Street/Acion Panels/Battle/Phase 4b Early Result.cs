using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The first result abilities of a creature, before any defeat is settled. The creature that attacked first goes first. The damage of a defeated creature follows.</summary>
    public sealed class ActionPanelBattleEarlyResultPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleEarlyResultPhase";
        public const string RequirementName = "Sorcerer Street Early Battle Result";

        private readonly int AttackOrderIndex;

        public ActionPanelBattleEarlyResultPhase(SorcererStreetMap Map, BattleContent BattleAssets, int AttackOrderIndex)
            : base(Map, PanelName, BattleAssets)
        {
            this.AttackOrderIndex = AttackOrderIndex;
        }

        public override void OnSelect()
        {
            StartEarlyResultAbilities(Map.GlobalSorcererStreetBattleContext, AttackOrderIndex);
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
                AddToPanelListAndSelect(new ActionPanelBattleEarlyResultPhase(Map, BattleAssets, 1));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleItemDefeatDamagePhase(Map, BattleAssets, 0));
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
            return new ActionPanelBattleEarlyResultPhase(Map, BattleAssets, AttackOrderIndex);
        }

        public static void StartEarlyResultAbilities(SorcererStreetBattleContext Battle, int AttackOrderIndex)
        {
            BattleCreatureInfo AbilityOwner = Battle.GetCreatureInAttackOrder(AttackOrderIndex);
            // A defeated creature only keeps these abilities while the board allows end-of-battle abilities.
            if (!Battle.CanUseBattleEffects || SorcererStreetBattleContext.IsBattleParalyzed(AbilityOwner) || (AbilityOwner.FinalHP <= 0 && !Battle.CanUseEndBattleEffects))
            {
                return;
            }

            Battle.StartCreatureAbilities(AbilityOwner, RequirementName);
        }
    }
}
