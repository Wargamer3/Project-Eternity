using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The victory abilities of a creature that survived an opponent it defeated. What the creature and its item do after their rewards follows.</summary>
    public sealed class ActionPanelBattleVictoryPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleVictoryPhase";
        public const string RequirementName = "Sorcerer Street Upon Victory";

        private readonly int AttackOrderIndex;

        public ActionPanelBattleVictoryPhase(SorcererStreetMap Map, BattleContent BattleAssets, int AttackOrderIndex)
            : base(Map, PanelName, BattleAssets)
        {
            this.AttackOrderIndex = AttackOrderIndex;
        }

        public override void OnSelect()
        {
            StartVictoryAbilities(Map.GlobalSorcererStreetBattleContext, AttackOrderIndex);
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
            AddToPanelListAndSelect(new ActionPanelBattleAfterBattleRewardsPhase(Map, BattleAssets, AttackOrderIndex));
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
            return new ActionPanelBattleVictoryPhase(Map, BattleAssets, AttackOrderIndex);
        }

        public static void StartVictoryAbilities(SorcererStreetBattleContext Battle, int AttackOrderIndex)
        {
            if (HasDefeatedOpponent(Battle, AttackOrderIndex))
            {
                Battle.StartCreatureAbilities(Battle.GetCreatureInAttackOrder(AttackOrderIndex), RequirementName);
            }
        }

        public static bool HasDefeatedOpponent(SorcererStreetBattleContext Battle, int AttackOrderIndex)
        {
            BattleCreatureInfo SurvivingCreature = Battle.GetCreatureInAttackOrder(AttackOrderIndex);
            BattleCreatureInfo DefeatedOpponent = Battle.GetCreatureInAttackOrder(1 - AttackOrderIndex);
            return !SurvivingCreature.DisplacedFromBattle && !DefeatedOpponent.DisplacedFromBattle && SurvivingCreature.FinalHP > 0 && DefeatedOpponent.FinalHP <= 0;
        }
    }
}
