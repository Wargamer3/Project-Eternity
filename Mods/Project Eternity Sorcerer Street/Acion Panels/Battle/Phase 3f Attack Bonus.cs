using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>What the attacking creature does once its hit has dealt damage.</summary>
    public sealed class ActionPanelBattleAttackBonusPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAttackBonusPhase";
        public const string RequirementName = "Sorcerer Street Attack Bonus";

        private readonly BattleCreatureInfo Attacker;
        private readonly BattleCreatureInfo Defender;

        public ActionPanelBattleAttackBonusPhase(SorcererStreetMap Map, BattleContent BattleAssets, BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
            : base(Map, PanelName, BattleAssets)
        {
            this.Attacker = Attacker;
            this.Defender = Defender;
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            Battle.SetBattleAbilityOwner(Attacker, Defender);
            Battle.AbilitySequence.StartAbilities(RequirementName);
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
            AddToPanelListAndSelect(new ActionPanelBattleAfterEnemySurvivedPhase(Map, BattleAssets, Attacker, Defender));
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
            return new ActionPanelBattleAttackBonusPhase(Map, BattleAssets, Attacker, Defender);
        }
    }
}
