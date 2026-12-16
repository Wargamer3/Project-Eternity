using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>What a creature does to an opponent that was able to regenerate, once that regeneration is over. The other creature's regeneration follows, then the defeat damage after recovery.</summary>
    public sealed class ActionPanelBattleAfterOpponentRegenerationPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAfterOpponentRegenerationPhase";
        public const string RequirementName = "Sorcerer Street After Opponent Regeneration";

        private readonly int AttackOrderIndex;

        public ActionPanelBattleAfterOpponentRegenerationPhase(SorcererStreetMap Map, BattleContent BattleAssets, int AttackOrderIndex)
            : base(Map, PanelName, BattleAssets)
        {
            this.AttackOrderIndex = AttackOrderIndex;
        }

        public override void OnSelect()
        {
            StartAfterOpponentRegenerationAbilities(Map.GlobalSorcererStreetBattleContext, AttackOrderIndex);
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
                AddToPanelListAndSelect(new ActionPanelBattleRegenerationPhase(Map, BattleAssets, 1));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleItemDefeatDamageAfterRecoveryPhase(Map, BattleAssets, 0));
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
            return new ActionPanelBattleAfterOpponentRegenerationPhase(Map, BattleAssets, AttackOrderIndex);
        }

        public static void StartAfterOpponentRegenerationAbilities(SorcererStreetBattleContext Battle, int AttackOrderIndex)
        {
            BattleCreatureInfo Regenerator = Battle.GetCreatureInAttackOrder(AttackOrderIndex);
            BattleCreatureInfo RegeneratorOpponent = Battle.GetCreatureInAttackOrder(1 - AttackOrderIndex);
            if (!Regenerator.RegenerationEligible || Regenerator.DisplacedFromBattle || Regenerator.FinalHP <= 0 || !Battle.CanUseEndBattleEffects)
            {
                return;
            }

            Battle.StartCreatureAbilities(RegeneratorOpponent, RequirementName);
        }
    }
}
