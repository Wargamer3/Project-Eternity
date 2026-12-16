using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>What the attacking creature does when the creature it hit is still standing. It is the last step of an attack: the attack panel underneath picks the next attack.</summary>
    public sealed class ActionPanelBattleAfterEnemySurvivedPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAfterEnemySurvivedPhase";
        public const string RequirementName = "Sorcerer Street After Enemy Survived";

        private readonly BattleCreatureInfo Attacker;
        private readonly BattleCreatureInfo Defender;

        public ActionPanelBattleAfterEnemySurvivedPhase(SorcererStreetMap Map, BattleContent BattleAssets, BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
            : base(Map, PanelName, BattleAssets)
        {
            this.Attacker = Attacker;
            this.Defender = Defender;
        }

        public override void OnSelect()
        {
            StartAfterEnemySurvivedAbilities(Map.GlobalSorcererStreetBattleContext, Attacker, Defender);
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
            return new ActionPanelBattleAfterEnemySurvivedPhase(Map, BattleAssets, Attacker, Defender);
        }

        public static void StartAfterEnemySurvivedAbilities(SorcererStreetBattleContext Battle, BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            if (Defender.FinalHP > 0 && !Defender.DisplacedFromBattle)
            {
                Battle.SetBattleAbilityOwner(Attacker, Defender);
                Battle.AbilitySequence.StartAbilities(RequirementName);
            }
        }
    }
}
