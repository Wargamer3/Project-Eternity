using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The last abilities of a defeated creature, once every reward has been given. The creature that attacked first goes first. The death of the defeated cards follows.</summary>
    public sealed class ActionPanelBattleLateDefeatPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleLateDefeatPhase";
        public const string RequirementName = "Sorcerer Street Late Defeat";

        private readonly int AttackOrderIndex;

        public ActionPanelBattleLateDefeatPhase(SorcererStreetMap Map, BattleContent BattleAssets, int AttackOrderIndex)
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
            if (AttackOrderIndex == 0)
            {
                AddToPanelListAndSelect(new ActionPanelBattleLateDefeatPhase(Map, BattleAssets, 1));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleCardDeathPhase(Map, BattleAssets));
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
            return new ActionPanelBattleLateDefeatPhase(Map, BattleAssets, AttackOrderIndex);
        }
    }
}
