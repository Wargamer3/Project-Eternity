using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>What the attacked creature does once the hit has landed. The attacker's bonus follows when the hit dealt damage.</summary>
    public sealed class ActionPanelBattleAfterDefensePhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAfterDefensePhase";
        public const string RequirementName = "Sorcerer Street After Defense";

        private readonly BattleCreatureInfo Attacker;
        private readonly BattleCreatureInfo Defender;
        private readonly int DamageDealt;

        public ActionPanelBattleAfterDefensePhase(SorcererStreetMap Map, BattleContent BattleAssets, BattleCreatureInfo Attacker, BattleCreatureInfo Defender, int DamageDealt)
            : base(Map, PanelName, BattleAssets)
        {
            this.Attacker = Attacker;
            this.Defender = Defender;
            this.DamageDealt = DamageDealt;
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            Battle.SetBattleAbilityOwner(Defender, Attacker);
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
            if (DamageDealt > 0)
            {
                AddToPanelListAndSelect(new ActionPanelBattleAttackBonusPhase(Map, BattleAssets, Attacker, Defender));
                return;
            }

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
            return new ActionPanelBattleAfterDefensePhase(Map, BattleAssets, Attacker, Defender, DamageDealt);
        }
    }
}
